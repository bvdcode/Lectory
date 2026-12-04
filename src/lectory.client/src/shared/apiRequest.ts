export class ApiError extends Error {
  readonly status: number | null;

  constructor(status: number | null, options?: ErrorOptions) {
    super(status === null ? "Network request failed" : String(status), options);
    this.status = status;
  }
}

export async function fetchApi(path: string, init?: RequestInit) {
  let response: Response;
  try {
    response = await fetch(path, init);
  } catch (error) {
    if (init?.signal?.aborted) {
      throw error;
    }
    throw new ApiError(null, { cause: error });
  }
  if (!response.ok) {
    throw new ApiError(response.status);
  }
  return response;
}
