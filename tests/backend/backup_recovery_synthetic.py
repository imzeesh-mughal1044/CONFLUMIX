"""Synthetic-only recovery exercise. No network, credentials or hosted records.

This verifies recovery invariants with Python SQLite, NOT PostgreSQL/Supabase
restoration, encryption, RLS, Auth sign-in or actual marketplace computation.
"""
import hashlib
import json
from pathlib import Path, PurePosixPath
import sqlite3
import tempfile
import unittest


def digest(value):
    return hashlib.sha256(value).hexdigest()


def verify_objects(root, manifest):
    for name, expected in manifest.items():
        path = PurePosixPath(name)
        if path.is_absolute() or ".." in path.parts or "\\" in name or ":" in name:
            raise ValueError("Unsafe object path")
        target = root.joinpath(*path.parts)
        if target.is_symlink() or not target.is_file():
            raise ValueError("Missing or unsafe object")
        if not target.resolve().is_relative_to(root.resolve()):
            raise ValueError("Object escaped root")
        if digest(target.read_bytes()) != expected:
            raise ValueError("Object integrity mismatch")


class RecoveryTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="conflumix-synthetic-recovery-")
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.source = sqlite3.connect(":memory:")
        self.addCleanup(self.source.close)
        self.source.executescript("""
            PRAGMA foreign_keys=ON;
            CREATE TABLE identity(id TEXT PRIMARY KEY);
            CREATE TABLE item(id INTEGER PRIMARY KEY AUTOINCREMENT,
              mode TEXT NOT NULL CHECK(mode IN ('TROVE','RELAY','FORGE','HAVEN')),
              owner TEXT NOT NULL REFERENCES identity(id));
            CREATE TABLE payment(id INTEGER PRIMARY KEY,item INTEGER REFERENCES item(id),
              cents INTEGER NOT NULL CHECK(cents>=0),reference TEXT UNIQUE);
            CREATE TABLE migration(version TEXT PRIMARY KEY);
            INSERT INTO identity VALUES('synthetic-owner'),('synthetic-other');
            INSERT INTO item(mode,owner) VALUES('TROVE','synthetic-owner'),
              ('RELAY','synthetic-other'),('FORGE','synthetic-owner'),('HAVEN','synthetic-other');
            INSERT INTO payment VALUES(1,1,12500,'synthetic-reference-1'),
              (2,4,2500,'synthetic-reference-2');
            INSERT INTO migration VALUES('synthetic-001');
        """)
        self.dump = "\n".join(self.source.iterdump()).encode()
        self.manifest = {"schema-data.sql": digest(self.dump),
                         "objects/synthetic.bin": digest(b"synthetic-object-only")}
        (self.root / "schema-data.sql").write_bytes(self.dump)
        (self.root / "objects").mkdir()
        (self.root / "objects/synthetic.bin").write_bytes(b"synthetic-object-only")
        self.restored = sqlite3.connect(":memory:")
        self.addCleanup(self.restored.close)
        self.restored.execute("PRAGMA foreign_keys=ON")
        self.restored.executescript(self.dump.decode())

    def test_schema_and_counts(self):
        for table in ("identity", "item", "payment", "migration"):
            self.assertEqual(self.source.execute(f"SELECT count(*) FROM {table}").fetchone(),
                             self.restored.execute(f"SELECT count(*) FROM {table}").fetchone())

    def test_referential_integrity(self):
        self.assertEqual([], self.restored.execute("PRAGMA foreign_key_check").fetchall())
        with self.assertRaises(sqlite3.IntegrityError):
            self.restored.execute("INSERT INTO item(mode,owner) VALUES('HAVEN','missing')")

    def test_ownership_all_modes(self):
        self.assertEqual(self.source.execute("SELECT id,mode,owner FROM item ORDER BY id").fetchall(),
                         self.restored.execute("SELECT id,mode,owner FROM item ORDER BY id").fetchall())

    def test_migration_consistency(self):
        self.assertEqual([("synthetic-001",)], self.restored.execute("SELECT version FROM migration").fetchall())

    def test_financial_consistency_and_uniqueness(self):
        self.assertEqual((15000, 2), self.restored.execute("SELECT sum(cents),count(DISTINCT reference) FROM payment").fetchone())
        with self.assertRaises(sqlite3.IntegrityError):
            self.restored.execute("INSERT INTO payment VALUES(3,1,1,'synthetic-reference-1')")

    def test_descriptive_reproducibility(self):
        query = "SELECT mode,count(*) FROM item GROUP BY mode ORDER BY mode"
        self.assertEqual(self.source.execute(query).fetchall(), self.restored.execute(query).fetchall())

    def test_sequence_continuity(self):
        self.assertEqual(5, self.restored.execute("INSERT INTO item(mode,owner) VALUES('FORGE','synthetic-owner')").lastrowid)

    def test_object_and_archive_integrity(self):
        verify_objects(self.root, self.manifest)

    def test_tampered_archive_rejected(self):
        (self.root / "schema-data.sql").write_bytes(b"changed")
        with self.assertRaises(ValueError):
            verify_objects(self.root, self.manifest)

    def test_missing_storage_bytes_rejected(self):
        (self.root / "objects/synthetic.bin").unlink()
        with self.assertRaises(ValueError):
            verify_objects(self.root, self.manifest)

    def test_traversal_rejected(self):
        for name in ("../outside", "/absolute", "C:/outside", "objects\\outside"):
            with self.assertRaises(ValueError):
                verify_objects(self.root, {name: "unused"})


if __name__ == "__main__":
    unittest.main(verbosity=2)
