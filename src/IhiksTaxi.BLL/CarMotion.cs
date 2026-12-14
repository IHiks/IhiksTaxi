using IhiksTaxi.Interfaces;

namespace IhiksTaxi.BLL;

// как показать назначенную машину: Point — где она сейчас, Target — куда едет,
// DurationMs — сколько длится движение (0 — машина стоит), AlongRoute — ехать по линии маршрута
public readonly record struct CarMotion(GeoPoint Point, GeoPoint? Target, int DurationMs, bool AlongRoute);
