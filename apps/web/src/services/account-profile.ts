import type { AuthSession } from "@/lib/auth";
import type { UserProfile } from "@/types/account";
import { accountRequest, accountResponse, announceAccountChange } from "./account-api";
import { locationCaption, locationRequest, type GeographicLocation } from "./locations";

export const profileEvent = "conflumix-account-profile";
export function defaultProfile(session: AuthSession): UserProfile {
  return { email: session.email, fullName: session.fullName, displayName: session.fullName,
    locality: "", bio: "", phone: "", avatarUrl: "", publicProfileEnabled: false, createdAt: "", updatedAt: "" };
}
// Historical prototype-only consumers receive defaults, never authoritative browser records.
export const readUserProfile = defaultProfile;
export function hasSavedProfile(_session: AuthSession) { void _session; return false; }
export async function getUserProfile(signal?: AbortSignal): Promise<UserProfile> {
  const profile = await accountRequest<UserProfile>("/api/account/profile", {signal});
  return {...profile, avatarUrl: ""};
}
export async function saveUserProfile(profile: UserProfile) {
  await accountResponse("/api/account/profile", {method: "PUT", headers: {"Content-Type": "application/json"},
    body: JSON.stringify({fullName: profile.fullName, displayName: profile.displayName, bio: profile.bio,
      phone: profile.phone, locality: profile.locality,locationId:profile.locationId,clearLocation:profile.clearLocation, publicProfileEnabled: profile.publicProfileEnabled, version: profile.version})});
  announceAccountChange(); return getUserProfile();
}
export async function getProfilePhoto(signal?: AbortSignal) {
  return URL.createObjectURL(await (await accountResponse("/api/account/profile/photo", {signal})).blob());
}
export async function uploadProfilePhoto(file: File) {
  const body = new FormData(); body.append("file", file);
  await accountResponse("/api/account/profile/photo", {method: "POST", body}); announceAccountChange();
}
export async function removeProfilePhoto() {
  await accountResponse("/api/account/profile/photo", {method: "DELETE"}); announceAccountChange();
}
export function profileCompletion(profile: UserProfile) {
  // Optional contacts, biography, location, photo and privacy choices never lower this indicator.
  return Math.round([profile.fullName, profile.displayName].filter(value => value.trim()).length / 2 * 100);
}
export type PublicProfile = {accountId: string; displayName: string; bio: string; locality: string; locationId?: string | null; hasPhoto: boolean;
  stores: {id: string; name: string; mode: string}[]; ratings: {mode: string; count: number; average: number}[]};
export async function getPublicUserProfile(id: string, signal?: AbortSignal) {
  const profile = await accountRequest<PublicProfile>(`/api/users/${encodeURIComponent(id)}`, {signal}, false);
  if (!profile.locationId) return profile;
  try {
    const location = await locationRequest<GeographicLocation>(`/${encodeURIComponent(profile.locationId)}`, signal);
    return {...profile, locality: locationCaption(location) || profile.locality};
  } catch (error) {
    if (signal?.aborted) throw error;
    // Retain the public API's safe name/legacy label if catalogue lookup is unavailable.
    return profile;
  }
}
