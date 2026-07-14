(() => {
    "use strict";

    const cdn = "https://d2fwno52vggyhx.cloudfront.net";
    const bounds = [[0, 0], [1024, 1024]];
    const groups = new Map();
    const categoryState = {
        boss: true,
        shop: true,
        extraction_point: true,
        chest: false
    };

    let map;
    let playerMarker;
    let locked = true;

    const prisonCrs = L.extend({}, L.CRS.Simple, {
        transformation: new L.Transformation(1, 0, -1, 1024)
    });

    function createMap() {
        map = L.map("map", {
            crs: prisonCrs,
            minZoom: -2,
            maxZoom: 2,
            zoomControl: false,
            attributionControl: false,
            doubleClickZoom: false,
            maxBounds: bounds,
            maxBoundsViscosity: 1,
            preferCanvas: true
        });

        L.tileLayer(`${cdn}/map/pvp_island/{z}/{x}_{y}.jpg`, {
            tileSize: 1024,
            minNativeZoom: 0,
            maxNativeZoom: 2,
            minZoom: -2,
            maxZoom: 2,
            noWrap: true,
            bounds,
            keepBuffer: 1
        }).addTo(map);

        map.fitBounds(bounds, { padding: [12, 12], animate: false });

        map.on("dblclick", handlePlayerPositionDoubleClick);

        document.getElementById("zoomIn").addEventListener("click", () => map.zoomIn());
        document.getElementById("zoomOut").addEventListener("click", () => map.zoomOut());
        document.getElementById("fitMap").addEventListener("click", fitMap);
        document.getElementById("findMe").addEventListener("click", centerPlayer);

        document.querySelectorAll(".map-actions, .map-title").forEach(element => {
            L.DomEvent.disableClickPropagation(element);
            L.DomEvent.disableScrollPropagation(element);
        });

        restorePlayerPosition();
    }

    async function loadMarkers() {
        const response = await fetch("markers.json", { cache: "no-cache" });
        if (!response.ok) {
            throw new Error(`Falha ao carregar marcadores: ${response.status}`);
        }

        const markers = await response.json();
        const unique = new Set();

        for (const marker of markers) {
            const key = `${marker.type}|${marker.name}|${marker.position[0]}|${marker.position[1]}`;
            if (unique.has(key)) {
                continue;
            }

            unique.add(key);
            addMarker(marker);
        }

        applyCategoryState();
    }

    function addMarker(marker) {
        const group = getOrCreateGroup(marker.type);
        const position = [marker.position[1], marker.position[0]];
        const mapMarker = L.marker(position, {
            icon: createMarkerIcon(marker),
            keyboard: false,
            riseOnHover: true,
            title: marker.name
        });

        mapMarker.bindTooltip(marker.name, {
            direction: "top",
            offset: [0, -9],
            opacity: 1
        });

        // Marcadores do Leaflet não propagam cliques para o mapa por padrão.
        // Isso mantém o posicionamento manual funcional mesmo sobre ícones.
        mapMarker.on("dblclick", handlePlayerPositionDoubleClick);

        mapMarker.addTo(group);
    }

    function handlePlayerPositionDoubleClick(event) {
        if (!locked && event?.latlng) {
            setPlayerPosition(event.latlng, true);
        }
    }

    function getOrCreateGroup(category) {
        if (!groups.has(category)) {
            groups.set(category, L.layerGroup());
        }

        return groups.get(category);
    }

    function createMarkerIcon(marker) {
        const sizes = {
            boss: 42,
            shop: 34,
            extraction_point: 36,
            chest: 20
        };
        const size = sizes[marker.type] || 30;
        const imageUrl = getMarkerImage(marker);

        return L.divIcon({
            className: "",
            html: `<div class="map-marker map-marker--${marker.type}"><img alt="" src="${imageUrl}"></div>`,
            iconSize: [size, size],
            iconAnchor: [size / 2, size / 2],
            tooltipAnchor: [0, -(size / 2)]
        });
    }

    function getMarkerImage(marker) {
        if (marker.type === "boss") {
            return `${cdn}/map/pvp_island/markers/${marker.icon}.png`;
        }

        if (marker.type === "shop") {
            return `${cdn}/map/markers/shop.png`;
        }

        if (marker.type === "extraction_point") {
            return `${cdn}/map/pvp_island/exit_marker.png`;
        }

        return `${cdn}/map/pvp_island/markers/chest.png`;
    }

    function applyCategoryState() {
        for (const [category, group] of groups.entries()) {
            if (categoryState[category] !== false) {
                if (!map.hasLayer(group)) {
                    group.addTo(map);
                }
            } else if (map.hasLayer(group)) {
                map.removeLayer(group);
            }
        }
    }

    function setPlayerPosition(latlng, persist) {
        if (!playerMarker) {
            playerMarker = L.marker(latlng, {
                draggable: true,
                keyboard: false,
                zIndexOffset: 2000,
                icon: L.divIcon({
                    className: "",
                    html: "<div class=\"player-marker\"></div>",
                    iconSize: [18, 18],
                    iconAnchor: [9, 9]
                })
            }).addTo(map);

            playerMarker.bindTooltip("Sua posição manual", {
                direction: "top",
                offset: [0, -13]
            });

            playerMarker.on("dragend", event => {
                savePlayerPosition(event.target.getLatLng());
            });
        } else {
            playerMarker.setLatLng(latlng);
        }

        if (persist) {
            savePlayerPosition(latlng);
        }
    }

    function savePlayerPosition(latlng) {
        localStorage.setItem("corepunk-player-position", JSON.stringify([latlng.lat, latlng.lng]));
    }

    function restorePlayerPosition() {
        try {
            const stored = JSON.parse(localStorage.getItem("corepunk-player-position"));
            if (Array.isArray(stored) && stored.length === 2) {
                setPlayerPosition(L.latLng(stored[0], stored[1]), false);
            }
        } catch {
            localStorage.removeItem("corepunk-player-position");
        }
    }

    function centerPlayer() {
        if (playerMarker) {
            map.panTo(playerMarker.getLatLng(), { animate: true });
        }
    }

    function fitMap() {
        map.fitBounds(bounds, { padding: [12, 12], animate: true });
    }

    function setPlayerPositionFromRatio(xRatio, yRatio) {
        const x = Math.min(1, Math.max(0, Number(xRatio)));
        const y = Math.min(1, Math.max(0, Number(yRatio)));
        const size = map.getSize();
        const containerPoint = L.point(size.x * x, size.y * y);
        const latlng = map.containerPointToLatLng(containerPoint);

        setPlayerPosition(latlng, true);
    }

    function setLocked(value) {
        locked = Boolean(value);
        document.body.classList.toggle("locked", locked);

        if (locked) {
            map.dragging.disable();
            map.scrollWheelZoom.disable();
            map.touchZoom.disable();
            map.boxZoom.disable();
            if (playerMarker) {
                playerMarker.dragging.disable();
            }
        } else {
            map.dragging.enable();
            map.scrollWheelZoom.enable();
            map.touchZoom.enable();
            map.boxZoom.enable();
            if (playerMarker) {
                playerMarker.dragging.enable();
            }
        }
    }

    window.corepunkMap = {
        setLocked,
        setCategories(nextState) {
            Object.assign(categoryState, nextState || {});
            applyCategoryState();
        },
        invalidate() {
            window.setTimeout(() => map.invalidateSize({ animate: false }), 30);
        },
        setPlayerPositionFromRatio,
        fit: fitMap
    };

    async function start() {
        const loading = document.getElementById("loading");
        const error = document.getElementById("error");

        try {
            createMap();
            await loadMarkers();
            setLocked(true);
            loading.hidden = true;

            window.chrome?.webview?.postMessage({ type: "map-ready" });
        } catch (exception) {
            loading.hidden = true;
            error.hidden = false;
            console.error(exception);
        }
    }

    start();
})();
