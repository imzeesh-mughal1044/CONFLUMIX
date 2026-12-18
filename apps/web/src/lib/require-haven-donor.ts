import {redirect} from "next/navigation";
import {createSupabaseServerClient} from "./supabase/server";
/** Optimistic route gate only; the API independently checks active identity and ownership. */
export async function requireHavenDonor(next:string){const client=await createSupabaseServerClient();const{data}=await client.auth.getUser();if(!data.user)redirect(`/auth/required?next=${encodeURIComponent(next)}`);}
