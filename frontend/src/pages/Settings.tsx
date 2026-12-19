import { useEffect, useState } from "react";
import { apiClient } from "../api/axios";
export default function Settings({
  session,
}: {
  session: { displayName?: string; username?: string; role?: string };
}) {
  const [data, setData] = useState<any>(null);
  const [error, setError] = useState("");
  useEffect(() => {
    if (session.role === "Admin") {
      apiClient
        .get("/api/settings")
        .then((r) => setData(r.data))
        .catch((e) => setError(e.message));
    }
  }, [session.role]);
  return (
    <section className="panel settings-panel">
      <h2>Account</h2>
      <p>
        {session.displayName} · {session.username} · {session.role}
      </p>
      {error && <div className="error-state">{error}</div>}{" "}
      {data && (
        <>
          <h3>System settings</h3>
          <p>
            {data.storeName} · {data.currencyCode} · Tax {data.taxPercent}%
          </p>
        </>
      )}
    </section>
  );
}
