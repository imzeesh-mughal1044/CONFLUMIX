/** Consume only the authenticated API response; private Storage URLs never reach the browser. */
export async function saveExecutionDownload(response: Response, filename: string) {
  if (!response.ok) {
    const fallback = response.status === 401 ? "Sign in again to download this file."
      : response.status === 503 ? "Private file delivery is unavailable. Please retry or contact the project administrator."
      : "This file is unavailable or you no longer have access.";
    let message = fallback;
    if (response.status === 503 || response.status === 404) {
      try {
        const problem: unknown = await response.json();
        if (problem && typeof problem === "object" && "title" in problem && typeof problem.title === "string") message = problem.title;
      } catch { /* An unavailable gateway may return HTML instead of ProblemDetails. */ }
    }
    throw new Error(message);
  }
  const blob = await response.blob();
  if (!blob.size) throw new Error("This attachment has no downloadable content.");
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = filename;
  link.hidden = true;
  document.body.appendChild(link);
  try { link.click(); }
  finally {
    link.remove();
    // Give the browser time to start reading the object URL, including on mobile.
    setTimeout(() => URL.revokeObjectURL(url), 30_000);
  }
}
