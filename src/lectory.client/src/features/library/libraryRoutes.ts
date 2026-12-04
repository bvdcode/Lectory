export const libraryPath = "/library";
export const coursePath = (id: string) => `${libraryPath}/categories/${id}`;
export const lessonPath = (id: string) => `${libraryPath}/lessons/${id}`;
export const noteHash = (id: string) => `#note-${id}`;
