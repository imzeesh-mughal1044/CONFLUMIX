import { ForgeWorkspace } from "@/components/tasks/forge-workspace";
import {Suspense} from "react";
export default function Layout({children}:{children:React.ReactNode}){return <Suspense fallback={<div className="route-loading" role="status">Loading FORGE Studio…</div>}><ForgeWorkspace>{children}</ForgeWorkspace></Suspense>;}
