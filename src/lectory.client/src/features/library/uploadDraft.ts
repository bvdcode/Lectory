import { newGuid } from "../../shared/newGuid";
const storeName = "lesson-uploads";

function openDrafts(): Promise<IDBDatabase> {
  return new Promise((resolve, reject) => {
    const request = indexedDB.open("lectory-uploads", 1);
    request.onupgradeneeded = () => request.result.createObjectStore(storeName);
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
}

export async function uploadDraft(
  key: string,
  finishedId?: string,
): Promise<string> {
  const db = await openDrafts();
  try {
    return await new Promise<string>((resolve, reject) => {
      const transaction = db.transaction(storeName, "readwrite");
      const store = transaction.objectStore(storeName);
      const request = store.get(key);
      let id = "";
      request.onsuccess = () => {
        if (typeof request.result === "string") {
          id = request.result;
        }
        if (finishedId) {
          if (id === finishedId) {
            store.delete(key);
          }
        } else if (!id) {
          id = newGuid();
          store.put(id, key);
        }
      };
      transaction.oncomplete = () => resolve(id);
      transaction.onabort = () => reject(transaction.error);
      transaction.onerror = () => reject(transaction.error);
    });
  } finally {
    db.close();
  }
}
