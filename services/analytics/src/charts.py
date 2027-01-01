"""Server-owned chart specifications rendered to PNG without browser/system services.

Only chart data enters this module; callers cannot submit SVG, paths, fonts, CSS
or URLs. Pygal escapes labels. resvg uses a bundled redistributable font so slim
Linux containers do not depend on host fonts, Cairo, Chrome or Pillow.
"""
from __future__ import annotations

import base64
from pathlib import Path

import numpy as np
import pygal
from pygal.style import Style
from resvg_py import svg_to_bytes

TEAL = "#0B5D63"
ORANGE = "#FF6B2C"
FONT = Path(__file__).with_name("fonts") / "DejaVuSans.ttf"
PALETTE = ("#1f77b4", "#ff7f0e", "#2ca02c", "#d62728", "#9467bd",
           "#8c564b", "#e377c2", "#7f7f7f", "#bcbd22", "#17becf")


def chart(kind, title, xlabel="", ylabel="", *, width=832, height=442, color=TEAL, **options):
    """Common static layout; never fetch remote tooltip scripts or styles."""
    style = Style(background="white", plot_background="white", foreground="#14201F",
                  foreground_strong="#14201F", foreground_subtle="#DDE4E5",
                  colors=(color,), font_family="DejaVu Sans", title_font_size=19,
                  label_font_size=14, major_label_font_size=14, legend_font_size=14,
                  value_font_size=14, opacity=1, opacity_hover=1)
    result = kind(title=title, x_title=xlabel, y_title=ylabel, width=width, height=height,
                  style=style, js=[], explicit_size=True, show_legend=False,
                  truncate_label=-1, truncate_legend=-1, margin=24,
                  show_x_guides=False, show_y_guides=False, **options)
    # Pygal's random SVG identifiers otherwise make identical cached/direct results differ.
    result.uuid = "conflumix"
    result.xml_filters.append(_static_svg)
    return result


def _static_svg(root):
    # Pygal emits an inline tooltip/config script even with js=[]; PNG needs no
    # script. Filter the generated tree, rather than parsing user-supplied XML.
    for parent in root.iter():
        for child in list(parent):
            classes = child.get("class", "").split()
            if isinstance(child.tag, str) and (child.tag.rsplit("}", 1)[-1] == "script"
                    or "guide" in classes and "line" in classes):
                parent.remove(child)
        # resvg does not reproduce Pygal's :not(.web) CSS text-anchor rule.
        # Pin the same anchor inline so the full label extends below the axis.
        classes = parent.get("class", "").split()
        if "histbar" in classes:
            for rectangle in parent:
                if isinstance(rectangle.tag, str) and rectangle.tag.rsplit("}", 1)[-1] == "rect":
                    rectangle.set("style", "stroke:white;stroke-width:1")
        if "axis" in classes and "x" in classes:
            for label in parent.iter():
                if isinstance(label.tag, str) and label.tag.rsplit("}", 1)[-1] == "text" and label.get("transform"):
                    anchor = "end" if "backwards" in label.get("class", "").split() else "start"
                    label.set("style", f"text-anchor:{anchor}")
    return root


def png_bytes(figure) -> bytes:
    if not FONT.is_file():
        raise RuntimeError("The bundled analytical chart font is missing.")
    return svg_to_bytes(svg_string=figure.render(is_unicode=True), skip_system_fonts=True,
                        font_files=[str(FONT)], font_family="DejaVu Sans", max_depth=128)


def data_uri(figure) -> str:
    return "data:image/png;base64," + base64.b64encode(png_bytes(figure)).decode("ascii")


def histogram(values, bins, title, xlabel, ylabel, *, width=832, height=442):
    # Same NumPy equal-width binning used by the former Matplotlib/Seaborn calls.
    counts, edges = np.histogram(np.asarray(values, dtype=float), bins=bins)
    result = chart(pygal.Histogram, title, xlabel, ylabel, width=width, height=height,
                   x_label_rotation=25)
    result.add(ylabel, [(int(count), float(left), float(right))
                       for count, left, right in zip(counts, edges[:-1], edges[1:])])
    return result


def bars(labels, values, title, xlabel, ylabel, *, horizontal=False, color=TEAL,
         width=832, height=442, percentage=False):
    options = {"range": (0, 100)} if percentage else {}
    result = chart(pygal.HorizontalBar if horizontal else pygal.Bar, title, xlabel, ylabel,
                   width=width, height=height, color=color,
                   x_label_rotation=0 if horizontal else 35, **options)
    result.x_labels = [str(value) for value in labels]
    result.add(ylabel if not horizontal else xlabel, [float(value) for value in values])
    return result


def line(labels, values, title, xlabel, ylabel, *, width=936, height=442):
    result = chart(pygal.Line, title, xlabel, ylabel, width=width, height=height,
                   x_label_rotation=30, show_dots=True, min_scale=0, stroke_style={"width": 2})
    result.x_labels = [str(value) for value in labels]
    result.add(ylabel, [float(value) for value in values])
    return result


def donut(labels, values, title):
    result = chart(pygal.Pie, title, width=676, height=494, inner_radius=.58,
                   start_angle=90, legend_at_bottom=True)
    result.show_legend = True
    result.config.style.colors = PALETTE
    total = sum(values)
    for label, value in zip(labels, values):
        result.add(f"{label} ({value / total:.1%})", float(value))
    return result
