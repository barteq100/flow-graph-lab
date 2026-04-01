const editors = new Map();
let nodeSequence = 1;
let edgeSequence = 1;

export function initEditor(host, instanceId, dotNetRef) {
    const cy = window.cytoscape({
        container: host,
        layout: { name: "preset" },
        boxSelectionEnabled: false,
        autoungrabify: false,
        wheelSensitivity: 0.18,
        style: [
            {
                selector: "node",
                style: {
                    "background-color": "#87b6ff",
                    label: "data(label)",
                    color: "#061220",
                    "font-weight": 700,
                    "font-size": 13,
                    "text-valign": "center",
                    "text-halign": "center",
                    width: 58,
                    height: 58,
                    "border-width": 2,
                    "border-color": "#0d1a33"
                }
            },
            {
                selector: "node.source",
                style: { "background-color": "#72f0be" }
            },
            {
                selector: "node.sink",
                style: { "background-color": "#ffbf7a" }
            },
            {
                selector: "node.path-node",
                style: {
                    "border-color": "#f7d96c",
                    "border-width": 4
                }
            },
            {
                selector: "node.connect-origin",
                style: {
                    "border-color": "#15b4ff",
                    "border-width": 4
                }
            },
            {
                selector: "node.source-side",
                style: { "background-blacken": -0.2 }
            },
            {
                selector: "node.sink-side",
                style: { "background-blacken": 0.25 }
            },
            {
                selector: "edge",
                style: {
                    width: 4,
                    "curve-style": "bezier",
                    "line-color": "#7f8fb8",
                    "target-arrow-color": "#7f8fb8",
                    "target-arrow-shape": "triangle",
                    label: "data(label)",
                    color: "#ecf2ff",
                    "font-size": 12,
                    "text-background-color": "#061220",
                    "text-background-opacity": 0.8,
                    "text-background-padding": 3,
                    "text-rotation": "autorotate"
                }
            },
            {
                selector: "edge.path-edge",
                style: {
                    "line-color": "#f7d96c",
                    "target-arrow-color": "#f7d96c",
                    width: 6
                }
            },
            {
                selector: "edge.cut-edge",
                style: {
                    "line-style": "dashed",
                    "line-color": "#ff8f70",
                    "target-arrow-color": "#ff8f70"
                }
            },
            {
                selector: ":selected",
                style: {
                    "overlay-color": "#15b4ff",
                    "overlay-opacity": 0.18,
                    "overlay-padding": 10
                }
            }
        ]
    });

    const editor = {
        cy,
        dotNetRef,
        sourceNodeId: null,
        sinkNodeId: null,
        suppress: false,
        connectFromNodeId: null,
        isConnectMode: false
    };

    editors.set(instanceId, editor);

    cy.on("tap", "node", event => {
        handleNodeTap(instanceId, event.target);
    });

    cy.on("select unselect dragfree add remove data", () => publish(instanceId));

    loadGraph(instanceId, { nodes: [], edges: [], sourceNodeId: null, sinkNodeId: null });
}

export function addNode(instanceId) {
    const editor = requireEditor(instanceId);
    const cy = editor.cy;
    const pan = cy.pan();
    const zoom = cy.zoom();
    const position = {
        x: (cy.width() / 2 - pan.x) / zoom,
        y: (cy.height() / 2 - pan.y) / zoom
    };

    editor.suppress = true;
    cy.add({
        group: "nodes",
        data: {
            id: nextNodeId(),
            label: `Node ${nodeSequence - 1}`,
            kind: "normal"
        },
        position
    });
    editor.suppress = false;
    publish(instanceId);
}

export function deleteSelection(instanceId) {
    const editor = requireEditor(instanceId);
    const selected = editor.cy.$(":selected");
    if (selected.length === 0) {
        return;
    }

    editor.suppress = true;
    selected.forEach(element => {
        const id = element.id();
        if (id === editor.sourceNodeId) {
            editor.sourceNodeId = null;
        }
        if (id === editor.sinkNodeId) {
            editor.sinkNodeId = null;
        }
    });
    selected.remove();
    editor.suppress = false;
    publish(instanceId);
}

export function beginConnectMode(instanceId) {
    const editor = requireEditor(instanceId);
    editor.connectFromNodeId = null;
    editor.isConnectMode = true;
    editor.cy.nodes().removeClass("connect-origin");
    applyRoleClasses(editor);
}

export function clearGraph(instanceId) {
    const editor = requireEditor(instanceId);
    editor.suppress = true;
    editor.cy.elements().remove();
    editor.sourceNodeId = null;
    editor.sinkNodeId = null;
    editor.connectFromNodeId = null;
    editor.isConnectMode = false;
    editor.suppress = false;
    publish(instanceId);
}

export function loadGraph(instanceId, graph) {
    const editor = requireEditor(instanceId);
    const cy = editor.cy;
    editor.suppress = true;
    cy.elements().remove();
    editor.sourceNodeId = graph.sourceNodeId ?? null;
    editor.sinkNodeId = graph.sinkNodeId ?? null;
    editor.connectFromNodeId = null;
    editor.isConnectMode = false;

    cy.add([
        ...graph.nodes.map(node => ({
            group: "nodes",
            data: {
                id: node.id,
                label: node.label,
                kind: node.kind ?? "normal"
            },
            position: {
                x: node.position.x,
                y: node.position.y
            }
        })),
        ...graph.edges.map(edge => ({
            group: "edges",
            data: {
                id: edge.id,
                source: edge.fromNodeId,
                target: edge.toNodeId,
                capacity: edge.capacity,
                label: String(edge.capacity)
            }
        }))
    ]);

    cy.fit(undefined, 40);
    editor.suppress = false;
    clearAnalysis(instanceId);
    publish(instanceId);
}

export function applyNodeUpdate(instanceId, nodeId, label, isSource, isSink) {
    const editor = requireEditor(instanceId);
    const node = editor.cy.getElementById(nodeId);
    if (node.empty()) {
        return;
    }

    editor.suppress = true;
    node.data("label", label && label.trim().length > 0 ? label.trim() : nodeId);
    editor.sourceNodeId = isSource ? nodeId : editor.sourceNodeId === nodeId ? null : editor.sourceNodeId;
    editor.sinkNodeId = isSink ? nodeId : editor.sinkNodeId === nodeId ? null : editor.sinkNodeId;
    if (editor.sourceNodeId === editor.sinkNodeId && editor.sourceNodeId !== null) {
        editor.sinkNodeId = null;
    }
    editor.suppress = false;
    publish(instanceId);
}

export function applyEdgeUpdate(instanceId, edgeId, capacity) {
    const editor = requireEditor(instanceId);
    const edge = editor.cy.getElementById(edgeId);
    if (edge.empty()) {
        return;
    }

    const normalizedCapacity = Math.max(1, Number(capacity || 1));
    editor.suppress = true;
    edge.data("capacity", normalizedCapacity);
    edge.data("label", String(normalizedCapacity));
    editor.suppress = false;
    publish(instanceId);
}

export function exportGraph(instanceId, fileName) {
    const graph = buildGraph(requireEditor(instanceId));
    const blob = new Blob([JSON.stringify(graph, null, 2)], { type: "application/json" });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = fileName;
    anchor.click();
    URL.revokeObjectURL(url);
}

export function setAnalysis(instanceId, result, stepIndex) {
    const editor = requireEditor(instanceId);
    const cy = editor.cy;

    cy.nodes().removeClass("path-node source-side sink-side");
    cy.edges().removeClass("path-edge cut-edge");

    const flowLookup = new Map();
    const cutEdges = new Set();

    if (stepIndex < result.steps.length) {
        const step = result.steps[stepIndex];
        step.edgeFlows.forEach(flow => flowLookup.set(flow.edgeId, flow));
        step.pathNodeIds.forEach(nodeId => cy.getElementById(nodeId).addClass("path-node"));
        step.pathEdgeIds.forEach(edgeId => cy.getElementById(edgeId).addClass("path-edge"));
    } else {
        result.finalFlows.forEach(flow => flowLookup.set(flow.edgeId, flow));
        result.sourceSideNodeIds.forEach(nodeId => cy.getElementById(nodeId).addClass("source-side"));
        result.sinkSideNodeIds.forEach(nodeId => cy.getElementById(nodeId).addClass("sink-side"));

        const sourceSide = new Set(result.sourceSideNodeIds);
        cy.edges().forEach(edge => {
            if (sourceSide.has(edge.data("source")) && !sourceSide.has(edge.data("target"))) {
                cutEdges.add(edge.id());
            }
        });
    }

    cy.edges().forEach(edge => {
        const flow = flowLookup.get(edge.id());
        const capacity = edge.data("capacity");
        edge.data("label", flow ? `${flow.flow}/${capacity}` : String(capacity));
        if (cutEdges.has(edge.id())) {
            edge.addClass("cut-edge");
        }
    });

    applyRoleClasses(editor);
}

export function clearAnalysis(instanceId) {
    const editor = requireEditor(instanceId);
    const cy = editor.cy;
    cy.nodes().removeClass("path-node source-side sink-side");
    cy.edges().removeClass("path-edge cut-edge");
    cy.edges().forEach(edge => edge.data("label", String(edge.data("capacity") ?? 1)));
    applyRoleClasses(editor);
}

export function disposeEditor(instanceId) {
    const editor = editors.get(instanceId);
    if (!editor) {
        return;
    }

    editor.cy.destroy();
    editors.delete(instanceId);
}

function registerExtensions() {
    if (cytoscapeRegistered) {
        return;
    }

    if (window.cytoscapeEdgehandles) {
        window.cytoscape.use(window.cytoscapeEdgehandles);
    }

    cytoscapeRegistered = true;
}

function publish(instanceId) {
    const editor = editors.get(instanceId);
    if (!editor || editor.suppress) {
        return;
    }

    applyRoleClasses(editor);
    editor.dotNetRef.invokeMethodAsync("OnEditorChanged", {
        graph: buildGraph(editor),
        selection: buildSelection(editor.cy)
    });
}

function buildGraph(editor) {
    sanitizeRoles(editor);
    return {
        nodes: editor.cy.nodes().map(node => ({
            id: node.id(),
            label: node.data("label") ?? node.id(),
            position: { x: node.position("x"), y: node.position("y") },
            kind: "normal"
        })),
        edges: editor.cy.edges().map(edge => ({
            id: edge.id(),
            fromNodeId: edge.data("source"),
            toNodeId: edge.data("target"),
            capacity: Number(edge.data("capacity") ?? 1)
        })),
        sourceNodeId: editor.sourceNodeId,
        sinkNodeId: editor.sinkNodeId
    };
}

function buildSelection(cy) {
    const selectedNode = cy.nodes(":selected")[0];
    const selectedEdge = cy.edges(":selected")[0];
    return {
        nodeId: selectedNode ? selectedNode.id() : null,
        edgeId: selectedEdge ? selectedEdge.id() : null
    };
}

function applyRoleClasses(editor) {
    sanitizeRoles(editor);
    editor.cy.nodes().removeClass("source sink connect-origin");
    if (editor.sourceNodeId) {
        editor.cy.getElementById(editor.sourceNodeId).addClass("source");
    }
    if (editor.sinkNodeId) {
        editor.cy.getElementById(editor.sinkNodeId).addClass("sink");
    }
    if (editor.connectFromNodeId) {
        editor.cy.getElementById(editor.connectFromNodeId).addClass("connect-origin");
    }
}

function sanitizeRoles(editor) {
    if (editor.sourceNodeId && editor.cy.getElementById(editor.sourceNodeId).empty()) {
        editor.sourceNodeId = null;
    }
    if (editor.sinkNodeId && editor.cy.getElementById(editor.sinkNodeId).empty()) {
        editor.sinkNodeId = null;
    }
}

function requireEditor(instanceId) {
    const editor = editors.get(instanceId);
    if (!editor) {
        throw new Error(`Editor '${instanceId}' was not initialized.`);
    }

    return editor;
}

function handleNodeTap(instanceId, node) {
    const editor = requireEditor(instanceId);
    const nodeId = node.id();

    if (!editor.isConnectMode) {
        return;
    }

    if (!editor.connectFromNodeId) {
        editor.connectFromNodeId = nodeId;
        applyRoleClasses(editor);
        return;
    }

    if (editor.connectFromNodeId === nodeId) {
        editor.connectFromNodeId = null;
        editor.isConnectMode = false;
        applyRoleClasses(editor);
        return;
    }

    if (editor.cy.edges(`[source = "${editor.connectFromNodeId}"][target = "${nodeId}"]`).length > 0) {
        editor.connectFromNodeId = null;
        editor.isConnectMode = false;
        applyRoleClasses(editor);
        publish(instanceId);
        return;
    }

    editor.suppress = true;
    editor.cy.add({
        group: "edges",
        data: {
            id: nextEdgeId(),
            source: editor.connectFromNodeId,
            target: nodeId,
            capacity: 1,
            label: "1"
        }
    });
    editor.connectFromNodeId = null;
    editor.isConnectMode = false;
    editor.suppress = false;
    publish(instanceId);
}

function nextNodeId() {
    return `n${nodeSequence++}`;
}

function nextEdgeId() {
    return `e${edgeSequence++}`;
}
