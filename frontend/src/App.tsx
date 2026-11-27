import { useState, useEffect } from "react";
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
    <main className="container">
      <nav>
        <ul>
          <li><h1>Shopping List</h1></li>
        </ul>
        {user && (
          <ul>
            <li>{user.email}{isAdmin && " (admin)"}</li>
            <li><button className="secondary outline" onClick={handleLogout}>Log out</button></li>
          </ul>
        )}
      </nav>

      {error && <p role="alert"><mark>{error}</mark></p>}

      {user === undefined && <p aria-busy="true">Loading…</p>}

      {user === null && <LoginForm onLogin={handleLogin} />}

      {user && (
        <>
          {isAdmin && (
            <ItemForm submitLabel="Add" onSubmit={(item) => run(() => createItem(item))} />
          )}

          <table>
            <thead>
              <tr>
                <th>Item</th>
                <th>Quantity</th>
                {isAdmin && <th></th>}
              </tr>
            </thead>
            <tbody>
              {items.map((item) => (
                <tr key={item.id}>
                  {editingId === item.id ? (
                    <td colSpan={3}>
                      <ItemForm
                        initial={item}
                        submitLabel="Save"
                        onCancel={() => setEditingId(null)}
                        onSubmit={async (changes) => {
                          const ok = await run(() => updateItem(item.id, changes));
                          if (ok) setEditingId(null);
                          return ok;
                        }}
                      />
                    </td>
                  ) : (
                    <>
                      <td>{item.name}</td>
                      <td>{item.quantity}</td>
                      {isAdmin && (
                        <td>
                          <div role="group">
                            <button className="secondary outline" onClick={() => setEditingId(item.id)}>Edit</button>
                            <button className="secondary outline" onClick={() => run(() => deleteItem(item.id))}>
                              Delete
                            </button>
                          </div>
                        </td>
                      )}
                    </>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </>
      )}
    </main>
  );
}

export default App;
