using UnityEngine;
using UnityEngine.UI;

internal sealed class PlayerUIFocusOutline_DLJ : Outline
{
    private Material originalMaterial;
    private Material outlineMaterial;

    internal void Show(Color color, Material material)
    {
        if (material != null && outlineMaterial != material)
        {
            originalMaterial = graphic.material;
            outlineMaterial = material;
            graphic.material = material;
        }

        effectColor = color;
        enabled = true;
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive()) return;

        int originalVertexCount = mesh.currentIndexCount;
        base.ModifyMesh(mesh);
        if (outlineMaterial == null) return;

        int outlineVertexCount = mesh.currentVertCount - originalVertexCount;
        UIVertex vertex = default;
        // The Canvas Shader Graph reads UV0.B to distinguish the offset outline geometry.
        for (int i = 0; i < outlineVertexCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.uv0.z = 1f;
            mesh.SetUIVertex(vertex, i);
        }
    }

    protected override void OnDisable()
    {
        if (outlineMaterial != null && graphic != null && graphic.material == outlineMaterial)
            graphic.material = originalMaterial;

        originalMaterial = null;
        outlineMaterial = null;
        base.OnDisable();
    }
}
