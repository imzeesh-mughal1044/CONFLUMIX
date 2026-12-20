"use client";
import type {ComponentPropsWithRef} from "react";
import "./theme-controls.css";

/** Native form semantics and platform keyboard behavior with shared visual tokens. */
export function ThemeSelect({className,...props}:ComponentPropsWithRef<"select">){return <select {...props} data-shared-control="select" className={className}/>}
