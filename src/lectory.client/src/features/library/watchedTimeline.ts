export function mergeWatched(
  saved: number[],
  played: TimeRanges,
  duration: number,
) {
  const spans: [number, number][] = [];
  for (let i = 0; i < saved.length; i += 2) {
    spans.push([saved[i], saved[i + 1]]);
  }
  for (let i = 0; i < played.length; i++) {
    const start = Math.round(played.start(i) * 1000),
      end = Math.min(duration, Math.round(played.end(i) * 1000));
    if (end > start) {
      spans.push([start, end]);
    }
  }
  spans.sort((a, b) => a[0] - b[0]);
  const merged: number[] = [];
  for (const [start, end] of spans) {
    const last = merged.length - 1;
    if (last < 0 || start > merged[last]) {
      merged.push(start, end);
    } else {
      merged[last] = Math.max(merged[last], end);
    }
  }
  return merged;
}
export function watchedPercent(watched: number[], duration: number) {
  let total = 0;
  for (let i = 0; i < watched.length; i += 2) {
    total += Math.max(0, Math.min(watched[i + 1], duration) - watched[i]);
  }
  if (!total || !duration) {
    return 0;
  }
  return total * 10 >= duration * 9
    ? 100
    : Math.max(1, Math.floor((total * 100) / duration));
}
