import { useState, useEffect } from "react";
import "./App.css";
import { createItem, deleteItem, getItems, updateItem, type Item } from "./api/items";
import { ItemForm } from "./components/ItemForm";

function App() {
  const [items, setItems] = useState<Item[]>([]);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getItems()
      .then(setItems)
      .catch((e: Error) => setError(e.message))
      .finally(() => setLoading(false));
  }, []);

  async function run(action: () => Promise<unknown>) {
    try {
      setError(null);
      await action();
      setItems(await getItems());
      return true;
    } catch (e) {
      setError((e as Error).message);
      return false;
    }
  }

  return (
    <>
      <main id="">
        <h1>Shopping List</h1>

        <ItemForm submitLabel="Create new" onSubmit={(item) => run(() => createItem(item))} />

        {error && <p role="alert">{error}</p>}
        {loading && <p>Laddar…</p>}

        <ul>
          {items.map((item) => (
            <li key={item.id}>
              {editingId === item.id ? (
                <>
                  <ItemForm
                    initial={item}
                    submitLabel="Spara"
                    onSubmit={async (changes) => {
                      const ok = await run(() => updateItem(item.id, changes));
                      if (ok) setEditingId(null);
                      return ok;
                    }}
                  />
                  <button onClick={() => setEditingId(null)}>Avbryt</button>
                </>
              ) : (
                <>
                  {item.name} ({item.quantity} st)
                  <button onClick={() => setEditingId(item.id)}>Ändra</button>
                  <button onClick={() => run(() => deleteItem(item.id))}>
                    Ta bort
                  </button>
                </>
              )}
            </li>
          ))}
        </ul>
      </main>

      <section id="spacer"></section>
    </>
  );
}

export default App;
