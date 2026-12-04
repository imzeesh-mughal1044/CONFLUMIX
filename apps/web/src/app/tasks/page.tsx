import type { Metadata } from "next";
import { TaskLanding } from "@/components/tasks/task-landing";
export const metadata:Metadata={title:"FORGE",description:"Turn Skills Into Solutions through short tasks, proposals, and focused collaboration."};
export default function TasksPage(){return <TaskLanding/>}
