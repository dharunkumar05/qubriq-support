import React, { useEffect, useRef } from 'react';
import * as THREE from 'three';

const STOP_COLORS = [
  0x3b82f6, // Stop 1 - Blue (nearest door)
  0x10b981, // Stop 2 - Emerald
  0xf59e0b, // Stop 3 - Amber
  0x8b5cf6, // Stop 4 - Violet
  0xec4899, // Stop 5 - Pink
  0x06b6d4, // Stop 6 - Cyan
];

export default function CargoViewer3D({ plan }) {
  const containerRef = useRef(null);

  useEffect(() => {
    const el = containerRef.current;
    if (!el || !plan) return;

    const width = el.clientWidth || 640;
    const height = 400;

    const scene = new THREE.Scene();
    scene.background = new THREE.Color(0x0b1120);

    const scale = 0.01; // cm to meters
    const L = plan.vehicleLengthCm * scale;
    const W = plan.vehicleWidthCm * scale;
    const H = plan.vehicleHeightCm * scale;

    const camera = new THREE.PerspectiveCamera(45, width / height, 0.1, 100);
    let angle = 0.7;
    let elevation = 0.5;
    let distance = Math.max(L, W, H) * 1.9;

    const updateCamera = () => {
      camera.position.set(
        L / 2 + distance * Math.cos(elevation) * Math.cos(angle),
        H / 2 + distance * Math.sin(elevation),
        W / 2 + distance * Math.cos(elevation) * Math.sin(angle)
      );
      camera.lookAt(L / 2, H / 2, W / 2);
    };
    updateCamera();

    const renderer = new THREE.WebGLRenderer({ antialias: true });
    renderer.setSize(width, height);
    el.innerHTML = '';
    el.appendChild(renderer.domElement);

    scene.add(new THREE.AmbientLight(0xffffff, 0.7));
    const dirLight = new THREE.DirectionalLight(0xffffff, 0.8);
    dirLight.position.set(10, 15, 10);
    scene.add(dirLight);

    // Vehicle container wireframe
    const containerGeo = new THREE.BoxGeometry(L, H, W);
    const edges = new THREE.EdgesGeometry(containerGeo);
    const wireframe = new THREE.LineSegments(
      edges,
      new THREE.LineBasicMaterial({ color: 0x94a3b8 })
    );
    wireframe.position.set(L / 2, H / 2, W / 2);
    scene.add(wireframe);

    // Floor grid
    const floorGeo = new THREE.PlaneGeometry(L, W);
    const floorMat = new THREE.MeshBasicMaterial({ color: 0x1e293b, side: THREE.DoubleSide });
    const floor = new THREE.Mesh(floorGeo, floorMat);
    floor.rotation.x = Math.PI / 2;
    floor.position.set(L / 2, 0, W / 2);
    scene.add(floor);

    // Cargo boxes
    plan.placements.forEach((p) => {
      const bL = p.lengthCm * scale;
      const bH = p.heightCm * scale;
      const bW = p.widthCm * scale;
      const geo = new THREE.BoxGeometry(bL * 0.98, bH * 0.98, bW * 0.98);
      const color = STOP_COLORS[(p.stopSequence - 1) % STOP_COLORS.length];
      const mat = new THREE.MeshLambertMaterial({ color, transparent: true, opacity: p.isFragile ? 0.72 : 0.92 });
      const mesh = new THREE.Mesh(geo, mat);
      mesh.position.set(
        p.xCm * scale + bL / 2,
        p.yCm * scale + bH / 2,
        p.zCm * scale + bW / 2
      );
      scene.add(mesh);

      const boxEdges = new THREE.EdgesGeometry(geo);
      const line = new THREE.LineSegments(boxEdges, new THREE.LineBasicMaterial({ color: 0x0f172a }));
      line.position.copy(mesh.position);
      scene.add(line);
    });

    let dragging = false;
    let lastX = 0;
    let lastY = 0;

    const onDown = (e) => { dragging = true; lastX = e.clientX; lastY = e.clientY; };
    const onUp = () => { dragging = false; };
    const onMove = (e) => {
      if (!dragging) return;
      angle += (e.clientX - lastX) * 0.01;
      elevation = Math.max(0.1, Math.min(1.4, elevation + (e.clientY - lastY) * 0.01));
      lastX = e.clientX;
      lastY = e.clientY;
      updateCamera();
      renderer.render(scene, camera);
    };
    const onWheel = (e) => {
      e.preventDefault();
      distance = Math.max(2, Math.min(30, distance + e.deltaY * 0.005));
      updateCamera();
      renderer.render(scene, camera);
    };

    const dom = renderer.domElement;
    dom.addEventListener('mousedown', onDown);
    window.addEventListener('mouseup', onUp);
    window.addEventListener('mousemove', onMove);
    dom.addEventListener('wheel', onWheel, { passive: false });

    renderer.render(scene, camera);

    return () => {
      dom.removeEventListener('mousedown', onDown);
      window.removeEventListener('mouseup', onUp);
      window.removeEventListener('mousemove', onMove);
      dom.removeEventListener('wheel', onWheel);
      renderer.dispose();
    };
  }, [plan]);

  return (
    <div>
      <div ref={containerRef} style={{ width: '100%', height: '400px', borderRadius: '8px', overflow: 'hidden', border: '1px solid var(--border)' }} />
      <p style={{ fontSize: '0.78rem', color: 'var(--text-muted)', marginTop: '0.4rem' }}>
        Drag to rotate · Scroll to zoom · Cab (last-drop) at X=0, Rear door (first-drop) at X=max.
      </p>
    </div>
  );
}
