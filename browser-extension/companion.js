(() => {
  "use strict";

  // Each toolbar click executes this file in the extension's isolated world.
  // A second click runs cleanup instead of creating a second companion.
  const stateKey = "__hompikeBrowserCompanionCleanup_010__";
  const previousCleanup = globalThis[stateKey];
  if (typeof previousCleanup === "function") {
    previousCleanup();
    return;
  }

  const SVG_NS = "http://www.w3.org/2000/svg";
  const host = document.createElement("div");
  host.setAttribute("aria-hidden", "true");
  host.setAttribute("data-hompike-companion", "true");
  const hostStyles = {
    all: "initial",
    position: "fixed",
    left: "12px",
    bottom: "4px",
    width: "180px",
    height: "104px",
    margin: "0",
    padding: "0",
    border: "0",
    background: "transparent",
    overflow: "visible",
    "z-index": "2147483647",
    "pointer-events": "none",
    contain: "layout style paint"
  };
  for (const [property, value] of Object.entries(hostStyles)) {
    host.style.setProperty(property, value, "important");
  }

  const shadow = host.attachShadow({ mode: "closed" });
  const style = document.createElement("style");
  style.textContent = [
    ":host { all: initial; }",
    "svg { display:block; width:180px; height:104px; overflow:visible; filter:drop-shadow(0 2px 2px rgba(0,0,0,.24)); transform-origin:center; }",
    ".dog-body { transform-box:fill-box; transform-origin:center; animation:bodyBob .62s ease-in-out infinite; }",
    ".tail { transform-box:fill-box; transform-origin:100% 80%; animation:tailWag .42s ease-in-out infinite alternate; }",
    ".leg .upper { transform-box:fill-box; transform-origin:60% 0%; }",
    ".leg .lower { transform-box:fill-box; transform-origin:60% 0%; }",
    ".walking .front-near .upper,.walking .rear-far .upper { animation:upperA .66s ease-in-out infinite; }",
    ".walking .front-far .upper,.walking .rear-near .upper { animation:upperB .66s ease-in-out infinite; }",
    ".walking .front-near .lower,.walking .rear-far .lower { animation:lowerA .66s ease-in-out infinite; }",
    ".walking .front-far .lower,.walking .rear-near .lower { animation:lowerB .66s ease-in-out infinite; }",
    ".resting .dog-body,.resting .tail,.resting .leg .upper,.resting .leg .lower { animation-play-state:paused; }",
    "#tongue { opacity:0; transform:scaleY(.1); transform-box:fill-box; transform-origin:50% 0%; }",
    ".licking #tongue { opacity:1; animation:tongueFlick .68s ease-in-out 2; }",
    "@keyframes bodyBob { 0%,100% { transform:translateY(0); } 50% { transform:translateY(-1.3px); } }",
    "@keyframes tailWag { from { transform:rotate(-8deg); } to { transform:rotate(12deg); } }",
    "@keyframes upperA { 0%,100% { transform:rotate(-15deg); } 50% { transform:rotate(17deg); } }",
    "@keyframes upperB { 0%,100% { transform:rotate(17deg); } 50% { transform:rotate(-15deg); } }",
    "@keyframes lowerA { 0%,100% { transform:rotate(9deg); } 50% { transform:rotate(-13deg); } }",
    "@keyframes lowerB { 0%,100% { transform:rotate(-13deg); } 50% { transform:rotate(9deg); } }",
    "@keyframes tongueFlick { 0%,100% { transform:scaleY(.12) translateY(0); } 35%,68% { transform:scaleY(1.05) translateY(1px); } }",
    "@media (prefers-reduced-motion: reduce) { .dog-body,.tail,.leg .upper,.leg .lower,#tongue { animation-duration:2.5s !important; } }"
  ].join("\n");
  shadow.appendChild(style);

  function svgElement(tag, attributes, parent) {
    const node = document.createElementNS(SVG_NS, tag);
    for (const [name, value] of Object.entries(attributes || {})) {
      node.setAttribute(name, String(value));
    }
    if (parent) parent.appendChild(node);
    return node;
  }

  const svg = svgElement("svg", {
    viewBox: "0 0 180 104", width: "180", height: "104",
    focusable: "false", "aria-hidden": "true"
  }, shadow);
  const dog = svgElement("g", { id: "dog", class: "dog walking" }, svg);

  const tail = svgElement("g", { class: "tail" }, dog);
  svgElement("path", {
    d: "M24 55 C12 58 7 50 10 41 C12 34 21 32 25 38 C28 43 23 47 19 45",
    fill: "none", stroke: "#171516", "stroke-width": "8.5",
    "stroke-linecap": "round", "stroke-linejoin": "round"
  }, tail);

  function addLeg(parent, x, y, className, farSide) {
    const leg = svgElement("g", {
      class: "leg " + className,
      transform: "translate(" + x + " " + y + ")"
    }, parent);
    const upper = svgElement("g", { class: "upper" }, leg);
    svgElement("path", {
      d: farSide ? "M0 0 Q-1 7 1 15" : "M0 0 Q2 8 1 15",
      fill: "none", stroke: farSide ? "#242021" : "#171516",
      "stroke-width": farSide ? "8.2" : "9.2", "stroke-linecap": "round"
    }, upper);
    const lowerPosition = svgElement("g", { transform: "translate(1 14)" }, upper);
    const lower = svgElement("g", { class: "lower" }, lowerPosition);
    svgElement("path", {
      d: "M0 0 Q-1 8 -1 18", fill: "none", stroke: "#ad7149",
      "stroke-width": "6.5", "stroke-linecap": "round"
    }, lower);
    svgElement("path", {
      d: "M-2 16 Q-10 14 -11 19 Q-11 22 -6 22 L3 22 Q7 21 4 18 Q1 16 -2 16Z",
      fill: "#c18a5d", stroke: "#8b593b", "stroke-width": ".65"
    }, lower);
    svgElement("circle", { cx: "1", cy: "14", r: "2.5", fill: "#c18a5d" }, upper);
  }

  addLeg(dog, 36, 57, "rear-far", true);
  addLeg(dog, 111, 55, "front-far", true);

  const body = svgElement("g", { class: "dog-body" }, dog);
  svgElement("path", {
    d: "M15 45 C22 35 40 31 62 33 C81 35 99 31 117 36 C132 40 140 49 135 58 C131 65 115 67 94 64 C68 61 42 66 24 62 C15 60 11 52 15 45Z",
    fill: "#191617", stroke: "#0f0d0e", "stroke-width": "1.1"
  }, body);
  svgElement("path", {
    d: "M98 39 C111 36 127 40 134 49 C136 55 130 61 121 63 C117 56 111 49 98 39Z",
    fill: "#98613f"
  }, body);
  svgElement("path", {
    d: "M105 48 C112 44 124 46 131 53 C127 61 119 64 111 62 C108 57 106 52 105 48Z",
    fill: "#b67b50"
  }, body);
  svgElement("path", {
    d: "M31 40 C55 33 84 37 111 38", fill: "none", stroke: "#3a3030",
    "stroke-width": "1.5", "stroke-linecap": "round", opacity: ".75"
  }, body);

  // Near-side limbs overlap the torso edge. Each leg has upper/lower segments
  // and a rounded knee/hock so the small silhouette stays visually connected.
  addLeg(dog, 43, 59, "rear-near", false);
  addLeg(dog, 116, 58, "front-near", false);

  svgElement("path", {
    d: "M108 38 C112 31 121 31 127 39 C132 46 129 55 121 59 C115 57 109 50 108 38Z",
    fill: "#b77a4e"
  }, dog);

  const head = svgElement("g", { transform: "translate(113 12)" }, dog);
  const headPose = svgElement("g", {}, head);
  svgElement("path", {
    d: "M4 16 C-3 10 -7 18 -6 29 C-5 40 1 46 8 40 C13 34 12 23 4 16Z",
    fill: "#171415", stroke: "#0d0b0c", "stroke-width": ".8"
  }, headPose);
  svgElement("path", {
    d: "M2 14 C7 4 20 2 30 7 C39 11 42 21 36 30 C31 38 16 39 7 33 C0 28 -2 21 2 14Z",
    fill: "#1c1819", stroke: "#0f0d0e", "stroke-width": "1"
  }, headPose);
  svgElement("path", {
    d: "M1 21 C-1 29 3 38 9 40 C14 37 15 29 11 22Z",
    fill: "#332526", opacity: ".85"
  }, headPose);
  svgElement("ellipse", {
    cx: "17", cy: "6.3", rx: "1.45", ry: ".8", fill: "#ddd4c8", opacity: ".78"
  }, headPose);
  svgElement("path", {
    d: "M27 21 C36 18 48 20 53 26 C55 31 50 36 42 36 L25 33 C21 29 22 24 27 21Z",
    fill: "#b8794b", stroke: "#8f5c3c", "stroke-width": ".8"
  }, headPose);
  svgElement("path", {
    d: "M36 28 C43 26 50 27 54 30 C52 34 47 36 40 35Z",
    fill: "#d09a6b", opacity: ".86"
  }, headPose);
  svgElement("path", {
    d: "M50 25 C54 24 57 26 57 29 C56 32 52 32 50 30Z", fill: "#171415"
  }, headPose);
  svgElement("path", {
    d: "M37 37 Q44 40 51 35", fill: "none", stroke: "#3b2420",
    "stroke-width": "1.1", "stroke-linecap": "round"
  }, headPose);
  svgElement("path", {
    d: "M20 14 Q25 10 30 14", fill: "none", stroke: "#9b6749",
    "stroke-width": "2", "stroke-linecap": "round"
  }, headPose);
  svgElement("ellipse", { cx: "25", cy: "18", rx: "3.4", ry: "4", fill: "#7d4a2d" }, headPose);
  svgElement("ellipse", { cx: "25", cy: "18", rx: "1.65", ry: "2.6", fill: "#110d0d" }, headPose);
  svgElement("circle", { cx: "24.4", cy: "16.9", r: ".8", fill: "#f4e3d2" }, headPose);
  const pupil = svgElement("g", {}, headPose);
  svgElement("circle", { cx: "25.6", cy: "18.3", r: "1.1", fill: "#080708" }, pupil);
  svgElement("path", {
    id: "tongue",
    d: "M49 34 C53 34 55 37 55 41 C55 46 52 49 50 46 C48 43 50 39 48 37Z",
    fill: "#d45b72", stroke: "#a84058", "stroke-width": ".7"
  }, headPose);

  document.documentElement.appendChild(host);

  let x = 12;
  let direction = 1;
  let lastFrame = performance.now();
  let nextPauseAt = lastFrame + randomBetween(4200, 7800);
  let pauseUntil = 0;
  let nextLickAt = lastFrame + randomBetween(9500, 16500);
  let lickTimeout = 0;
  let animationFrame = 0;
  let pointerKnown = false;
  let pointerX = 0;
  let pointerY = 0;
  let disposed = false;

  function randomBetween(min, max) {
    return min + Math.random() * (max - min);
  }

  function clamp(value, min, max) {
    return Math.max(min, Math.min(max, value));
  }

  function updatePointer(event) {
    // Only viewport coordinates are consumed. The event target, composed path,
    // page text, URL, and form data are deliberately never inspected.
    pointerX = event.clientX;
    pointerY = event.clientY;
    pointerKnown = true;
  }

  function pointerLeftViewport() {
    pointerKnown = false;
  }

  function updateGaze() {
    if (!pointerKnown) {
      headPose.setAttribute("transform", "rotate(0 24 25)");
      pupil.setAttribute("transform", "translate(0 0)");
      return;
    }
    const eyeWorldX = x + (direction > 0 ? 138 : 42);
    const eyeWorldY = window.innerHeight - 4 - 104 + 30;
    const localDx = (pointerX - eyeWorldX) * direction;
    const localDy = pointerY - eyeWorldY;
    const angle = clamp(Math.atan2(localDy, Math.max(25, Math.abs(localDx))) * 5.2, -8, 8);
    headPose.setAttribute("transform", "rotate(" + angle.toFixed(2) + " 24 25)");
    const pupilX = clamp(localDx / 36, -1.25, 1.25).toFixed(2);
    const pupilY = clamp(localDy / 32, -1, 1).toFixed(2);
    pupil.setAttribute("transform", "translate(" + pupilX + " " + pupilY + ")");
  }

  function startLick(now) {
    dog.classList.add("licking");
    if (lickTimeout) clearTimeout(lickTimeout);
    lickTimeout = setTimeout(() => {
      dog.classList.remove("licking");
      lickTimeout = 0;
    }, 1360);
    nextLickAt = now + randomBetween(10500, 18500);
  }

  function frame(now) {
    if (disposed) return;
    const delta = Math.min((now - lastFrame) / 1000, 0.05);
    lastFrame = now;
    const maxX = Math.max(8, window.innerWidth - 188);
    x = clamp(x, 8, maxX);

    if (now >= nextPauseAt && now >= pauseUntil) {
      pauseUntil = now + randomBetween(800, 1700);
      nextPauseAt = pauseUntil + randomBetween(5200, 9100);
    }
    const walking = now >= pauseUntil;
    dog.classList.toggle("walking", walking);
    dog.classList.toggle("resting", !walking);

    if (walking) {
      x += direction * 24 * delta;
      if (x >= maxX) {
        x = maxX;
        direction = -1;
      } else if (x <= 8) {
        x = 8;
        direction = 1;
      }
    }

    host.style.setProperty("left", x.toFixed(1) + "px", "important");
    svg.style.transform = direction < 0 ? "scaleX(-1)" : "none";
    updateGaze();
    if (now >= nextLickAt) startLick(now);
    animationFrame = requestAnimationFrame(frame);
  }

  function onResize() {
    x = clamp(x, 8, Math.max(8, window.innerWidth - 188));
  }

  function cleanup() {
    if (disposed) return;
    disposed = true;
    cancelAnimationFrame(animationFrame);
    if (lickTimeout) clearTimeout(lickTimeout);
    window.removeEventListener("pointermove", updatePointer, true);
    window.removeEventListener("pointerleave", pointerLeftViewport, true);
    window.removeEventListener("resize", onResize, true);
    host.remove();
    delete globalThis[stateKey];
  }

  window.addEventListener("pointermove", updatePointer, { capture: true, passive: true });
  window.addEventListener("pointerleave", pointerLeftViewport, { capture: true, passive: true });
  window.addEventListener("resize", onResize, { capture: true, passive: true });
  globalThis[stateKey] = cleanup;
  animationFrame = requestAnimationFrame(frame);
})();