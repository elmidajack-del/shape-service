document.addEventListener("DOMContentLoaded", () => {
    const form = document.getElementById("shapeForm");
    const resultEl = document.getElementById("result");
    const previewEl = document.getElementById("preview");
    const table = document.getElementById("shapesTable");
    const tbody = document.getElementById("shapesBody");
    const isAdmin = table?.dataset.isAdmin === "true";

    const formatLabel = (fmt) => (fmt === 0 || fmt === "Svg" ? "SVG" : "GeoJSON");

    function escapeHtml(value) {
        return String(value)
            .replaceAll("&", "&amp;")
            .replaceAll("<", "&lt;")
            .replaceAll(">", "&gt;")
            .replaceAll('"', "&quot;");
    }

    function createGeoJsonSvg(geojson, size = 48) {
        const geometry =
            geojson?.type === "Feature"
                ? geojson.geometry
                : geojson?.type === "FeatureCollection"
                    ? geojson.features?.[0]?.geometry
                    : geojson;

        if (!geometry || (geometry.type !== "Polygon" && geometry.type !== "MultiPolygon")) {
            return null;
        }

        const polygons =
            geometry.type === "Polygon" ? [geometry.coordinates] : geometry.coordinates;

        let minX = Infinity, minY = Infinity, maxX = -Infinity, maxY = -Infinity;
        for (const poly of polygons) {
            for (const ring of poly) {
                for (const [x, y] of ring) {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }

        if (!Number.isFinite(minX) || !Number.isFinite(maxX)) return null;

        const width = maxX - minX || 1;
        const height = maxY - minY || 1;
        const pad = Math.max(width, height) * 0.08;

        // Flip Y so geographic north points up in SVG screen coordinates
        const pathData = polygons
            .map((poly) =>
                poly
                    .map((ring) =>
                        ring
                            .map(([x, y], i) => {
                                const svgX = x - minX;
                                const svgY = maxY - y;
                                return `${i === 0 ? "M" : "L"}${svgX.toFixed(4)},${svgY.toFixed(4)}`;
                            })
                            .join(" ") + " Z"
                    )
                    .join(" ")
            )
            .join(" ");

        const svgNS = "http://www.w3.org/2000/svg";
        const svg = document.createElementNS(svgNS, "svg");
        svg.setAttribute("class", "shape-only");
        svg.setAttribute(
            "viewBox",
            `${-pad} ${-pad} ${width + pad * 2} ${height + pad * 2}`
        );
        svg.setAttribute("width", String(size));
        svg.setAttribute("height", String(size));
        svg.setAttribute("fill", "currentColor");
        svg.setAttribute("fill-opacity", "0.25");
        svg.setAttribute("stroke", "currentColor");
        svg.setAttribute("stroke-width", String((Math.max(width, height) / size) * 1.5));
        svg.setAttribute("stroke-linejoin", "round");
        svg.style.background = "transparent";
        svg.style.display = "block";

        const path = document.createElementNS(svgNS, "path");
        path.setAttribute("d", pathData);
        path.setAttribute("fill-rule", "evenodd");
        svg.appendChild(path);

        return svg;
    }

    async function hydrateGeoJsonPreviews() {
        const slots = tbody?.querySelectorAll(".geojson-preview[data-id]") ?? [];
        for (const slot of slots) {
            const id = slot.dataset.id;
            try {
                // Does NOT increment ViewCount
                const res = await fetch(`/api/shapes/${encodeURIComponent(id)}/content`);
                if (!res.ok) continue;
                const data = await res.json();
                const svg = createGeoJsonSvg(data, 48);
                if (svg) {
                    slot.replaceChildren(svg);
                }
            } catch {
                slot.textContent = "Invalid GeoJSON";
            }
        }
    }

    async function showMainPreview(shape) {
        if (!previewEl) return;

        const isSvg = shape.format === 0 || shape.format === "Svg";
        if (isSvg) {
            // Does NOT increment ViewCount
            previewEl.src = `/api/shapes/${encodeURIComponent(shape.id)}/content`;
            previewEl.style.display = "block";
            return;
        }

        previewEl.style.display = "none";
        let geoPreview = document.getElementById("geoPreview");
        if (!geoPreview) {
            geoPreview = document.createElement("div");
            geoPreview.id = "geoPreview";
            geoPreview.className = "shape-only";
            previewEl.insertAdjacentElement("afterend", geoPreview);
        }

        try {
            // Does NOT increment ViewCount
            const res = await fetch(`/api/shapes/${encodeURIComponent(shape.id)}/content`);
            if (!res.ok) return;
            const data = await res.json();
            const svg = createGeoJsonSvg(data, 240);
            if (svg) {
                geoPreview.replaceChildren(svg);
                geoPreview.style.display = "block";
            }
        } catch {
            geoPreview.style.display = "none";
        }
    }

    async function loadShapes() {
        if (!tbody) return;
        try {
            const res = await fetch("/api/shapes");
            if (!res.ok) throw new Error(`HTTP ${res.status}`);
            const shapes = await res.json();

            if (!shapes.length) {
                tbody.innerHTML = `<tr><td colspan="5">No shapes uploaded yet.</td></tr>`;
                return;
            }

            tbody.innerHTML = shapes.map((s) => {
                const isSvg = s.format === 0 || s.format === "Svg";
                const thumb = isSvg
                    ? `<img class="shape-only" src="/api/shapes/${encodeURIComponent(s.id)}/content" alt="" style="width:48px;height:48px;object-fit:contain;" />`
                    : `<div class="geojson-preview shape-only" data-id="${escapeHtml(s.id)}" style="width:48px;height:48px;"></div>`;

                const rawUrl = `/api/shapes/${encodeURIComponent(s.id)}/content?countView=true`;
                const deleteBtn = isAdmin
                    ? `<button type="button" class="delete-btn" data-id="${escapeHtml(s.id)}">Delete</button>`
                    : "";

                return `
        <tr data-id="${escapeHtml(s.id)}">
            <td>${thumb}</td>
            <td>${escapeHtml(s.name)}</td>
            <td>${formatLabel(s.format)}</td>
            <td>${s.bytes} B</td>
            <td>
                <a class="raw-link" data-id="${escapeHtml(s.id)}" href="${rawUrl}" target="_blank" rel="noopener">Raw</a>
            </td>
            <td class="views-cell">${s.viewCount ?? 0}</td>
            <td>
                ${deleteBtn}
            </td>
        </tr>`;
            }).join("");

            await hydrateGeoJsonPreviews();
        } catch (err) {
            tbody.innerHTML = `<tr><td colspan="5">Failed to load shapes: ${escapeHtml(err.message)}</td></tr>`;
        }
    }

    tbody?.addEventListener("click", async (e) => {
        const rawLink = e.target.closest(".raw-link");
        if (rawLink) {
            const viewsCell = rawLink.closest("tr")?.querySelector(".views-cell");
            if (viewsCell) {
                const current = parseInt(viewsCell.textContent, 10) || 0;
                viewsCell.textContent = String(current + 1);
            }
            pendingRawRefresh = true;
            return;
        }
        const btn = e.target.closest(".delete-btn");
        if (!btn) return;

        const id = btn.dataset.id;
        if (!id || !confirm("Delete this shape?")) return;

        btn.disabled = true;
        try {
            const res = await fetch(`/api/shapes/${encodeURIComponent(id)}`, { method: "DELETE" });
            if (res.status === 401 || res.status === 403) {
                throw new Error("Only admins can delete shapes.");
            }
            if (!res.ok && res.status !== 404) {
                throw new Error(`Delete failed (${res.status})`);
            }
            if (previewEl?.src?.includes(`/api/shapes/${id}/content`)) {
                previewEl.style.display = "none";
                previewEl.removeAttribute("src");
            }
            const geoPreview = document.getElementById("geoPreview");
            if (geoPreview) {
                geoPreview.replaceChildren();
                geoPreview.style.display = "none";
            }
            await loadShapes();
        } catch (err) {
            resultEl.textContent = `Delete error: ${err.message}`;
            btn.disabled = false;
        }
    });

    form?.addEventListener("submit", async (e) => {
        e.preventDefault();
        resultEl.textContent = "Uploading...";
        previewEl.style.display = "none";
        const geoPreview = document.getElementById("geoPreview");
        if (geoPreview) geoPreview.style.display = "none";

        try {
            const formData = new FormData(form);
            const res = await fetch("/api/shapes", { method: "POST", body: formData });
            const data = await res.json();
            resultEl.textContent = JSON.stringify(data, null, 2);

            if (res.ok && data.shape) {
                await showMainPreview(data.shape);
            }
            await loadShapes();
        } catch (err) {
            resultEl.textContent = `Upload failed: ${err.message}`;
        }
    });

    loadShapes();
});