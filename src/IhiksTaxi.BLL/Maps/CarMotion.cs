using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

public readonly record struct CarMotion(GeoPoint Point, GeoPoint? Target, int DurationMs, bool AlongRoute);
