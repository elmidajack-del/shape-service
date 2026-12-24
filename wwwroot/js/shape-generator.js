(() => {
    const typeEl = document.getElementById("genType");
    const pointsEl = document.getElementById("genPoints");
    const colorEl = document.getElementById("genColor");
    const strokeEl = document.getElementById("genStroke");
    const genBtn = document.getElementById("genBtn");
    const downloadBtn = document.getElementById("genDownloadBtn");
    const uploadBtn = document.getElementById("genUploadBtn");
    const previewEl = document.getElementById("genPreview");
    const statusEl = document.getElementById("genStatus");

    if (!genBtn || !previewEl) return;

    let currentSvg = "";
    let currentName = "";

    function randomBetween(min, max) {
        return min + Math.random() * (max - min);
    }

    function buildRandomSvg({ type, points, fill, stroke }) {
        const size = 200;
        const cx = size / 2;
        const cy = size / 2;
        const n = Math.max(3, Math.min(40, Number(points) || 8));

        let body = "";

        if (type === "star") {
            const verts = [];
            const total = n * 2;
            const outerR = randomBetween(70, 90);
            const innerR = randomBetween(24, outerR * 0.58);
            const startAngle = randomBetween(0, Math.PI * 2);

            for (let i = 0; i < total; i++) {
                const angle = startAngle + (i * Math.PI * 2) / total;
                const r = i % 2 === 0 ? outerR : innerR;
                const x = (cx + Math.cos(angle) * r).toFixed(2);
                const y = (cy + Math.sin(angle) * r).toFixed(2);
                verts.push(`${x},${y}`);
            }

            body = `<polygon points="${verts.join(" ")}" fill="${fill}" stroke="${stroke}" stroke-width="2" stroke-linejoin="round" />`;
        } else if (type === "blob") {
            const pts = [];
            const startAngle = randomBetween(0, Math.PI * 2);

            for (let i = 0; i < n; i++) {
                const angle = startAngle + (i * Math.PI * 2) / n;
                const r = randomBetween(45, 88);
                pts.push({
                    x: cx + Math.cos(angle) * r,
                    y: cy + Math.sin(angle) * r
                });
            }

            const mid = (a, b) => ({ x: (a.x + b.x) / 2, y: (a.y + b.y) / 2 });
            const firstMid = mid(pts[n - 1], pts[0]);
            let d = `M ${firstMid.x.toFixed(2)} ${firstMid.y.toFixed(2)} `;

            for (let i = 0; i < n; i++) {
                const curr = pts[i];
                const next = pts[(i + 1) % n];
                const m = mid(curr, next);
                d += `Q ${curr.x.toFixed(2)} ${curr.y.toFixed(2)} ${m.x.toFixed(2)} ${m.y.toFixed(2)} `;
            }
            d += "Z";

            body = `<path d="${d.trim()}" fill="${fill}" stroke="${stroke}" stroke-width="2" />`;
        } else {
            const verts = [];
            const angles = Array.from({ length: n }, () => Math.random() * Math.PI * 2)
                .sort((a, b) => a - b);

            for (const angle of angles) {
                const r = randomBetween(40, 88);
                const x = (cx + Math.cos(angle) * r).toFixed(2);
                const y = (cy + Math.sin(angle) * r).toFixed(2);
                verts.push(`${x},${y}`);
            }

            body = `<polygon points="${verts.join(" ")}" fill="${fill}" stroke="${stroke}" stroke-width="2" stroke-linejoin="round" />`;
        }

        return [
            `<?xml version="1.0" encoding="UTF-8"?>`,
            `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${size} ${size}" width="${size}" height="${size}">`,
            `  ${body}`,
            `</svg>`
        ].join("\n");
    }

    function setStatus(msg) {
        if (statusEl) statusEl.textContent = msg;
    }

    genBtn.addEventListener("click", () => {
        const type = typeEl?.value || "polygon";
        const points = parseInt(pointsEl?.value || "8", 10);
        const fill = colorEl?.value || "#2563eb";
        const stroke = strokeEl?.value || "#111827";

        currentSvg = buildRandomSvg({ type, points, fill, stroke });
        currentName = `random-${type}-${points}-${Date.now()}.svg`;

        previewEl.innerHTML = currentSvg;
        if (downloadBtn) downloadBtn.disabled = false;
        if (uploadBtn) uploadBtn.disabled = false;
        setStatus(`Generated ${currentName}`);
    });

    downloadBtn?.addEventListener("click", () => {
        if (!currentSvg) return;

        const blob = new Blob([currentSvg], { type: "image/svg+xml;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = url;
        link.download = currentName || "random-shape.svg";
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(url);
    });

    uploadBtn?.addEventListener("click", async () => {
        if (!currentSvg) return;

        uploadBtn.disabled = true;
        setStatus("Uploading...");

        try {
            const file = new File(
                [currentSvg],
                currentName || "random-shape.svg",
                { type: "image/svg+xml" }
            );
            const formData = new FormData();
            formData.append("file", file);

            const res = await fetch("/api/shapes", {
                method: "POST",
                body: formData
            });

            if (!res.ok) {
                const msg = await res.text();
                setStatus(`Upload failed (HTTP ${res.status}): ${msg}`);
                return;
            }

            setStatus(`Uploaded ${currentName}`);
            if (typeof window.loadShapes === "function") {
                await window.loadShapes();
            }
        } catch (err) {
            setStatus(`Upload error: ${err.message}`);
        } finally {
            uploadBtn.disabled = false;
        }
    });
})();