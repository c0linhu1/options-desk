// Linear interpolation over a sampled curve, for reading a value off a chart between its points.

export interface CurvePoint {
  x: number;
  y: number;
}

/** The curve's value at `x`, interpolated linearly between the two points around it. `points` must be in
 * ascending x. Null when `x` is outside the points' range or there are no points. */
export function interpolate(points: readonly CurvePoint[], x: number): number | null {
  if (points.length === 0 || x < points[0].x || x > points[points.length - 1].x) return null;
  for (let i = 1; i < points.length; i++) {
    const [a, b] = [points[i - 1], points[i]];
    if (x <= b.x) return a.y + ((x - a.x) / (b.x - a.x)) * (b.y - a.y);
  }
  return points[0].y; // a single point, at exactly x
}
