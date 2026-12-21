import { useEffect, useState } from 'react'

type ApiStatus = 'checking' | 'online' | 'offline'

function App() {
  const [status, setStatus] = useState<ApiStatus>('checking')

  useEffect(() => {
    // Cancels the request if the component unmounts before the answer arrives.
    const controller = new AbortController()

    // "/api" is forwarded to the ASP.NET API: by Vite in development, by nginx in Docker.
    fetch('/api/health', { signal: controller.signal })
      .then((response) => setStatus(response.ok ? 'online' : 'offline'))
      .catch(() => {
        if (!controller.signal.aborted) setStatus('offline')
      })

    return () => controller.abort()
  }, [])

  return (
    <main>
      <h1>JobMatch AI</h1>
      <p>Compare your resume with a job posting.</p>
      <p role="status">
        API: <strong className={status}>{status}</strong>
      </p>
    </main>
  )
}

export default App
