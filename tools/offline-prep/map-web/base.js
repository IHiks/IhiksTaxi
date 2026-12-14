/* Офлайн-подложка карты Иванова: Leaflet рисует локальные GeoJSON-слои.
   Ни одного внешнего запроса — все данные берутся рядом по относительным путям.
   Состояние заказа (точки А/Б, маршрут, машины) страница сама опрашивает у локального
   сервера, поэтому при смене статуса поездки карта не перезагружается и не сбрасывается. */
(function () {
	"use strict";

	var center = [57.0, 40.97];
	var POLL_MS = 1000;
	var DETAIL_ROADS_MIN_ZOOM = 14;

	var map = L.map("map", { preferCanvas: true, zoomControl: true, attributionControl: false });
	map.setView(center, 12);
	var roadRenderer = L.canvas({ padding: 0.5 });

	// здания кладём в отдельную панель под дорогами,
	// иначе их заливка перекрывает улицы при крупном масштабе
	map.createPane("buildings");
	map.getPane("buildings").style.zIndex = 350;
	var buildingRenderer = L.canvas({ pane: "buildings" });

	function fetchJson(url) {
		return fetch(url).then(function (response) {
			if (!response.ok) {
				throw new Error(url + " -> " + response.status);
			}
			return response.json();
		});
	}

	// отсутствие отдельного слоя не должно ломать всю карту
	function loadLayer(url, build) {
		return fetchJson(url).then(build).catch(function () { });
	}

	// Подложка перекрашивается вместе с темой приложения: страница получает
	// сигнал window.ihiksSetTheme(true|false) и переводит слои на другой набор цветов.
	var THEMES = {
		light: {
			roads: {
				motorway: "#243b53", trunk: "#243b53", primary: "#334e68",
				secondary: "#486581", tertiary: "#627d98",
				major: "#486581", minor: "#9fb3c8"
			},
			buildings: { color: "#f0b88a", weight: 0.5, fillColor: "#ffe3c4", fillOpacity: 0.95 },
			route: "#ff8000"
		},
		dark: {
			roads: {
				motorway: "#4d7fa3", trunk: "#4d7fa3", primary: "#436c8c",
				secondary: "#3a5f7d", tertiary: "#34536b",
				major: "#3a5f7d", minor: "#2b4155"
			},
			buildings: { color: "#2f4a5e", weight: 0.5, fillColor: "#1e3242", fillOpacity: 0.95 },
			route: "#ff911f"
		}
	};
	var darkMode = false;

	function palette() {
		return darkMode ? THEMES.dark : THEMES.light;
	}

	function roadStyle(highway, major) {
		var roads = palette().roads;
		return {
			color: roads[highway] || (major ? roads.major : roads.minor),
			weight: major ? 3 : 1.2,
			opacity: major ? 0.88 : 0.68
		};
	}

	function featureRoadStyle(feature) {
		return roadStyle(feature.properties.h, feature.properties.major === true);
	}

	function buildRoadLayer(geo, forceMajor) {
		return L.geoJSON(geo, {
			renderer: roadRenderer,
			style: function (feature) {
				return forceMajor
					? roadStyle(feature.properties.h, true)
					: featureRoadStyle(feature);
			},
			onEachFeature: function (feature, layer) {
				if (forceMajor && feature.properties.n) {
					layer.bindTooltip(feature.properties.n, { sticky: true });
				}
			}
		}).addTo(map);
	}

	// подписи населённых пунктов показываем не сразу: чем крупнее объект,
	// тем при меньшем масштабе он появляется, чтобы карта не была забита именами
	var PLACE_MIN_ZOOM = {
		city: 9, town: 11, quarter: 12, neighbourhood: 13, suburb: 12,
		village: 13, hamlet: 14, locality: 14, mall: 16
	};
	var PLACE_FALLBACK_ZOOM = 14;
	var BUILDINGS_MIN_ZOOM = 16;

	var layers = [];
	var placeMarkers = [];
	var roadsLayer = null;
	var detailRoadsLayer = null;
	var detailRoadsTask = null;

	layers.push(fetchJson("roads-major.geojson").catch(function () {
		return fetchJson("roads.geojson");
	}).then(function (geo) {
		roadsLayer = buildRoadLayer(geo, false);
	}).catch(function () { }));

	layers.push(loadLayer("places.geojson", function (geo) {
		var group = L.layerGroup().addTo(map);
		L.geoJSON(geo, {
			pointToLayer: function (feature, latlng) {
				var kind = feature.properties.kind || "";
				var labelClass = kind === "mall"
					? "place-label mall"
					: (["city", "town", "village"].indexOf(kind) < 0
						? "place-label district"
						: "place-label");
				var minZoom = PLACE_MIN_ZOOM.hasOwnProperty(kind)
					? PLACE_MIN_ZOOM[kind]
					: PLACE_FALLBACK_ZOOM;
				var marker = L.marker(latlng, {
					interactive: false,
					icon: L.divIcon({ className: "place-marker", html:
						'<span class="' + labelClass + '">' +
						feature.properties.name + "</span>",
						iconSize: [0, 0] })
				});
				placeMarkers.push({ marker: marker, minZoom: minZoom });
				return marker;
			}
		}).addTo(group);
	}));

	var buildingsLayer = null;
	var buildingsTask = null;

	function updateLabels() {
		var zoom = map.getZoom();
		for (var i = 0; i < placeMarkers.length; i++) {
			var element = placeMarkers[i].marker.getElement();
			if (element) {
				element.classList.toggle("place-hidden", zoom < placeMarkers[i].minZoom);
			}
		}
	}

	function updateBuildings() {
		if (map.getZoom() < BUILDINGS_MIN_ZOOM) {
			if (buildingsLayer && map.hasLayer(buildingsLayer)) {
				map.removeLayer(buildingsLayer);
			}
			return;
		}
		if (buildingsLayer) {
			if (!map.hasLayer(buildingsLayer)) {
				buildingsLayer.addTo(map);
			}
			return;
		}
		if (!buildingsTask) {
			// слой зданий тяжёлый, поэтому читаем его только когда он реально нужен
			buildingsTask = loadLayer("buildings.geojson", function (geo) {
				if (!geo || !geo.features || !geo.features.length) {
					return;
				}
				buildingsLayer = L.geoJSON(geo, {
					renderer: buildingRenderer,
					style: palette().buildings
				});
				updateBuildings();
			});
		}
	}

	function updateRoads() {
		if (map.getZoom() < DETAIL_ROADS_MIN_ZOOM) {
			if (detailRoadsLayer && map.hasLayer(detailRoadsLayer)) {
				map.removeLayer(detailRoadsLayer);
			}
			return;
		}

		if (detailRoadsLayer) {
			if (!map.hasLayer(detailRoadsLayer)) {
				detailRoadsLayer.addTo(map);
			}
			return;
		}

		if (!detailRoadsTask) {
			detailRoadsTask = loadLayer("roads-detail.geojson", function (geo) {
				if (geo && geo.features && geo.features.length) {
					detailRoadsLayer = buildRoadLayer(geo, false);
				}
			});
		}
	}

	function updateLayerVisibility() {
		updateLabels();
		updateRoads();
		updateBuildings();
	}

	map.on("zoomend", updateLayerVisibility);

	// --- состояние заказа: точки А/Б, маршрут и машины ---

	var pinA = null;
	var pinB = null;
	var routeLayer = null;
	var carMarkers = {};
	var lastFit = "";
	var lastRouteKey = "";
	var lastCarsKey = "";
	var lastStateJson = "";

	function pinIcon(text) {
		return L.divIcon({ className: "", html: '<div class="pin">' + text + "</div>",
			iconSize: [26, 26], iconAnchor: [13, 13] });
	}

	function updatePin(current, latlng, text, name) {
		if (!latlng) {
			if (current) {
				map.removeLayer(current);
			}
			return null;
		}
		if (current) {
			current.setLatLng(latlng);
			current.setTooltipContent(name || text);
			return current;
		}
		return L.marker(latlng, { icon: pinIcon(text) })
			.addTo(map)
			.bindTooltip(name || text);
	}

	// маршрут рисуем только когда есть обе точки; без дорожной линии показываем
	// лишь при приблизительном расстоянии — выдуманный путь не рисуем
	function updateRoute(a, b, geometry, approximate) {
		var routeKey = JSON.stringify([a, b, geometry, !!approximate]);
		if (routeKey === lastRouteKey) {
			return;
		}
		lastRouteKey = routeKey;

		if (routeLayer) {
			map.removeLayer(routeLayer);
			routeLayer = null;
		}
		if (!a || !b) {
			return;
		}
		if (geometry) {
			routeLayer = L.geoJSON(geometry, { style: { color: palette().route, weight: 5 } }).addTo(map);
		} else if (approximate) {
			routeLayer = L.polyline([a, b], { color: palette().route, weight: 4, dashArray: "8 8" }).addTo(map);
		}
	}

	function carIcon(assigned) {
		var cls = assigned ? "car-marker assigned" : "car-marker";
		return L.divIcon({ className: "", html:
			'<div class="' + cls + '">' +
			'<svg viewBox="0 0 24 24" width="18" height="18" xmlns="http://www.w3.org/2000/svg">' +
			'<path fill="#fff" d="M18.92 6.01C18.72 5.42 18.16 5 17.5 5h-11c-.66 0-1.21.42-1.42 1.01L3 12v8c0' +
			' .55.45 1 1 1h1c.55 0 1-.45 1-1v-1h12v1c0 .55.45 1 1 1h1c.55 0 1-.45 1-1v-8l-2.08-5.99zM6.5 16c-.83' +
			' 0-1.5-.67-1.5-1.5S5.67 13 6.5 13 8 13.67 8 14.5 7.33 16 6.5 16zm11 0c-.83 0-1.5-.67-1.5-1.5s.67-1.5' +
			' 1.5-1.5 1.5.67 1.5 1.5-.67 1.5-1.5 1.5zM5 11l1.5-4.5h11L19 11H5z"/></svg></div>',
			iconSize: [26, 26], iconAnchor: [13, 13] });
	}

	function carLabel(car) {
		return car.vehicle ? car.name + " — " + car.vehicle : car.name;
	}

	// линия маршрута как точки [широта, долгота]; в GeoJSON они лежат в обратном порядке
	function routePath(geometry) {
		if (!geometry || !geometry.coordinates) {
			return null;
		}
		var line = [];
		if (geometry.type === "LineString") {
			line = geometry.coordinates;
		} else if (geometry.type === "MultiLineString") {
			geometry.coordinates.forEach(function (part) {
				line = line.concat(part);
			});
		}
		if (line.length < 2) {
			return null;
		}
		return line.map(function (point) {
			return [point[1], point[0]];
		});
	}

	// длины отрезков пути, чтобы вести машину по нему равномерно
	function measurePath(path) {
		var segments = [];
		var total = 0;
		for (var i = 1; i < path.length; i++) {
			var length = L.latLng(path[i - 1]).distanceTo(L.latLng(path[i]));
			segments.push(length);
			total += length;
		}
		return { segments: segments, total: total };
	}

	function pointOnPath(path, metrics, distance) {
		if (metrics.total <= 0 || distance <= 0) {
			return L.latLng(path[0]);
		}
		if (distance >= metrics.total) {
			return L.latLng(path[path.length - 1]);
		}
		var passed = 0;
		for (var i = 0; i < metrics.segments.length; i++) {
			var segment = metrics.segments[i];
			if (passed + segment >= distance) {
				var ratio = segment === 0 ? 0 : (distance - passed) / segment;
				var a = L.latLng(path[i]);
				var b = L.latLng(path[i + 1]);
				return L.latLng(a.lat + (b.lat - a.lat) * ratio, a.lng + (b.lng - a.lng) * ratio);
			}
			passed += segment;
		}
		return L.latLng(path[path.length - 1]);
	}

	var carAnimations = {};
	var animationFrame = null;

	// назначенная машина едет по пути всё расчётное время; скип статуса переносит её в точку сразу
	function stepAnimations() {
		animationFrame = null;
		var now = performance.now();
		var running = false;
		Object.keys(carAnimations).forEach(function (id) {
			var animation = carAnimations[id];
			var progress = animation.duration > 0 ? (now - animation.start) / animation.duration : 1;
			if (progress > 1) {
				progress = 1;
			}
			animation.marker.setLatLng(pointOnPath(animation.path, animation.metrics,
				animation.metrics.total * progress));
			if (progress >= 1) {
				delete carAnimations[id];
			} else {
				running = true;
			}
		});
		if (running) {
			animationFrame = window.requestAnimationFrame(stepAnimations);
		}
	}

	function startCarAnimation(id, marker, path, durationMs) {
		carAnimations[id] = {
			marker: marker,
			path: path,
			metrics: measurePath(path),
			start: performance.now(),
			duration: durationMs
		};
		if (animationFrame === null) {
			animationFrame = window.requestAnimationFrame(stepAnimations);
		}
	}

	function stopCarAnimation(id) {
		delete carAnimations[id];
	}

	// машины обновляем по стабильному id водителя: они не мигают и не создаются заново
	function updateCars(cars, geometry, approachGeometry) {
		var carsKey = JSON.stringify(cars.map(function (car) {
			return [car.id, car.lat, car.lng, car.name, car.vehicle, car.assigned,
				car.target || null, car.durationMs || 0, !!car.alongRoute, !!car.approach];
		})) + "|" + (geometry ? 1 : 0) + (approachGeometry ? 1 : 0);
		if (carsKey === lastCarsKey) {
			return;
		}
		lastCarsKey = carsKey;

		var road = routePath(geometry);
		var approachRoad = routePath(approachGeometry);
		var seen = {};
		for (var i = 0; i < cars.length; i++) {
			var car = cars[i];
			var id = String(car.id);
			seen[id] = true;

			var marker = carMarkers[id];
			var latlng = [car.lat, car.lng];

			if (!marker) {
				marker = L.marker(latlng, { icon: carIcon(car.assigned) })
					.bindTooltip(carLabel(car))
					.addTo(map);
				marker.assigned = car.assigned;
				carMarkers[id] = marker;
			} else {
				if (marker.assigned !== car.assigned) {
					marker.setIcon(carIcon(car.assigned));
					marker.assigned = car.assigned;
				}
				marker.setTooltipContent(carLabel(car));
			}

			var path = car.approach ? approachRoad : car.alongRoute ? road : null;

			if (car.target && car.durationMs > 0) {
				var movement = path || [latlng, [car.target[0], car.target[1]]];
				startCarAnimation(id, marker, movement, car.durationMs);
			} else {
				stopCarAnimation(id);
				marker.setLatLng(latlng);
			}
		}

		Object.keys(carMarkers).forEach(function (id) {
			if (!seen[id]) {
				stopCarAnimation(id);
				map.removeLayer(carMarkers[id]);
				delete carMarkers[id];
			}
		});
	}

	// вид подгоняем только когда меняются сами точки А/Б, а не при каждом обновлении статуса
	function fitView(a, b) {
		if (!a && !b) {
			return;
		}
		var key = JSON.stringify([a, b]);
		if (key === lastFit) {
			return;
		}
		lastFit = key;

		setTimeout(function () {
			map.invalidateSize();
			if (a && b) {
				map.fitBounds(L.latLngBounds([a, b]).pad(0.3));
			} else {
				map.setView(a || b, 13);
			}
		}, 120);
	}

	function render(state) {
		var a = state.from;
		var b = state.to;

		pinA = updatePin(pinA, a, "\u0410", state.fromName);
		pinB = updatePin(pinB, b, "\u0411", state.toName);

		updateRoute(a, b, state.geometry, state.approximate);
		updateCars(state.cars || [], state.geometry, state.approachGeometry);
		fitView(a, b);
	}

	function pull() {
		fetch("route.json?t=" + Date.now(), { cache: "no-store" })
			.then(function (response) {
				if (!response.ok) {
					throw new Error("route.json -> " + response.status);
				}
				return response.text();
			})
			.then(function (text) {
				if (text === lastStateJson) {
					return;
				}
				lastStateJson = text;
				render(JSON.parse(text));
			})
			.catch(function () { });
	}

	Promise.all(layers).then(function () {
		updateLayerVisibility();
	});

	// Перекрашивание уже нарисованных слоёв: цвет в Leaflet задаётся при
	// создании, поэтому при смене темы стили нужно проставить заново.
	function restyle() {
		var paints = palette();
		[roadsLayer, detailRoadsLayer].forEach(function (layer) {
			if (!layer) {
				return;
			}
			layer.eachLayer(function (child) {
				if (child.setStyle && child.feature) {
					child.setStyle(featureRoadStyle(child.feature));
				}
			});
		});
		if (buildingsLayer) {
			buildingsLayer.eachLayer(function (child) {
				if (child.setStyle) {
					child.setStyle(paints.buildings);
				}
			});
		}
		if (routeLayer) {
			routeLayer.setStyle({ color: paints.route });
		}
	}

	function applyTheme(dark) {
		dark = !!dark;
		if (dark === darkMode) {
			return true;
		}
		darkMode = dark;
		document.documentElement.classList.toggle("dark", dark);
		restyle();
		return true;
	}

	window.ihiksSetTheme = applyTheme;

	pull();
	setInterval(pull, POLL_MS);
})();
