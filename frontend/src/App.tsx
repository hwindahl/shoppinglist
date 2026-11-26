import { useState, useEffect } from "react";
import "./App.css";
import { getCurrentUser, login, logout, type User } from "./api/auth";
import { createItem, deleteItem, getItems, updateItem, UnauthorizedError, type Item } from "./api/items";
import { ItemForm } from "./components/ItemForm";
import { LoginForm } from "./components/LoginForm";

function App() {
  // undefined = still checking whether there is a session, null = logged out
  const [user, setUser] = useState<User | null | undefined>(undefined);
  const [items, setItems] = useState<Item[]>([]);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const isAdmin = user?.roles.includes("Admin") ?? false;

  // On page load: restore an existing session (auth cookie) and its items.
  useEffect(() => {
    getCurrentUser()
      .then(async (current) => {
        if (current) setItems(await getItems());
        setUser(current);
      })
      .catch((e: Error) => {
        setError(e.message);
        setUser(null);
      });
  }, []);

  function showLoggedOut() {
    setUser(null);
    setItems([]);
    setEditingId(null);
  }

  function handleError(e: unknown) {
    if (e instanceof UnauthorizedError) {
      // Session expired: fall back to the login form.
      showLoggedOut();
      return;
    }
    setError((e as Error).message);
  }

  async function run(action: () => Promise<unknown>) {
    try {
      setError(null);
      await action();
      setItems(await getItems());
      return true;
    } catch (e) {
      handleError(e);
      return false;
    }
  }

  async function handleLogin(email: string, password: string) {
    await login(email, password);
    setError(null);
    try {
      const current = await getCurrentUser();
      if (current) setItems(await getItems());
      setUser(current);
    } catch (e) {
      handleError(e);
    }
  }

  async function handleLogout() {
    try {
      await logout();
    } catch (e) {
      setError((e as Error).message);
      return;
    }
    setError(null);
    showLoggedOut();
  }

  return (
    <>
      <main id="">
        <h1>Shopping List</h1>

        {user === undefined && <p>Loading…</p>}

        {user === null && <LoginForm onLogin={handleLogin} />}

        {user && (
          <>
            <p>
              Logged in as {user.email}
              {isAdmin && " (admin)"}{" "}
              <button onClick={handleLogout}>Log out</button>
            </p>

            {isAdmin && (
              <ItemForm submitLabel="Create new" onSubmit={(item) => run(() => createItem(item))} />
            )}

            <ul>
              {items.map((item) => (
                <li key={item.id}>
                  {editingId === item.id ? (
                    <>
                      <ItemForm
                        initial={item}
                        submitLabel="Save"
                        onSubmit={async (changes) => {
                          const ok = await run(() => updateItem(item.id, changes));
                          if (ok) setEditingId(null);
                          return ok;
                        }}
                      />
                      <button onClick={() => setEditingId(null)}>Cancel</button>
                    </>
                  ) : (
                    <>
                      {item.name} ({item.quantity})
                      {isAdmin && (
                        <>
                          <button onClick={() => setEditingId(item.id)}>Edit</button>
                          <button onClick={() => run(() => deleteItem(item.id))}>
                            Delete
                          </button>
                        </>
                      )}
                    </>
                  )}
                </li>
              ))}
            </ul>
          </>
        )}

        {error && <p role="alert">{error}</p>}
      </main>

      <section id="spacer"></section>
    </>
  );
}

export default App;
