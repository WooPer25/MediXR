using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AjnaMed.UI
{
    /// <summary>
    /// Bends a UGUI Graphic (Image) or TextMeshProUGUI smoothly onto a cylindrical arc
    /// centered on the parent Canvas, while preserving native ScrollRect and raycast behavior.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class CurvedUIElement : BaseMeshEffect
    {
        [Tooltip("Cylinder radius in Canvas space (smaller = stronger curve).")]
        [SerializeField] private float curveRadius = 1150f;

        [Tooltip("Horizontal subdivisions per quad for smooth curved borders and cards.")]
        [SerializeField, Range(1, 32)] private int horizontalSubdivisions = 20;

        private Canvas _rootCanvas;
        private TMP_Text _tmpText;
        private readonly List<UIVertex> _inputVerts = new List<UIVertex>();
        private readonly List<UIVertex> _outputVerts = new List<UIVertex>();

        protected override void OnEnable()
        {
            base.OnEnable();
            _rootCanvas = GetComponentInParent<Canvas>();
            _tmpText = GetComponent<TMP_Text>();
            if (_tmpText != null)
            {
                _tmpText.OnPreRenderText += OnPreRenderTMP;
                _tmpText.ForceMeshUpdate();
            }
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            if (_tmpText != null)
                _tmpText.OnPreRenderText -= OnPreRenderTMP;
            if (graphic != null)
                graphic.SetVerticesDirty();
            base.OnDisable();
        }

        public void Configure(float radius, int subdivisions)
        {
            curveRadius = Mathf.Max(200f, radius);
            horizontalSubdivisions = Mathf.Clamp(subdivisions, 1, 32);
            if (_tmpText != null)
                _tmpText.ForceMeshUpdate();
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || _tmpText != null || vh.currentVertCount == 0)
                return;

            if (_rootCanvas == null)
                _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas == null)
                return;

            _inputVerts.Clear();
            vh.GetUIVertexStream(_inputVerts);
            _outputVerts.Clear();

            Transform canvasTf = _rootCanvas.transform;
            Transform localTf = transform;
            float r = Mathf.Max(200f, curveRadius);

            // Subdivide triangle pairs (quads) horizontally so wide bars/borders bend smoothly
            for (int i = 0; i + 5 < _inputVerts.Count; i += 6)
            {
                // UGUI emits quads as 2 triangles: (0,1,2) and (2,3,0) or (0,1,2) and (3,4,5)
                UIVertex v0 = _inputVerts[i];
                UIVertex v1 = _inputVerts[i + 1];
                UIVertex v2 = _inputVerts[i + 2];
                UIVertex v3 = _inputVerts[i + 4]; // opposite corner in standard UGUI stream

                // Check if standard UGUI quad layout (6 verts sharing 2 diagonal verts)
                bool isAxisAlignedQuad =
                    Mathf.Approximately(v0.position.x, v1.position.x) &&
                    Mathf.Approximately(v1.position.y, v2.position.y);

                if (!isAxisAlignedQuad || horizontalSubdivisions <= 1)
                {
                    for (int k = 0; k < 6; k++)
                    {
                        UIVertex v = _inputVerts[i + k];
                        v.position = BendPoint(v.position, localTf, canvasTf, r);
                        _outputVerts.Add(v);
                    }
                    continue;
                }

                // v0 = bottom-left, v1 = top-left, v2 = top-right, v3 = bottom-right
                int segs = horizontalSubdivisions;
                for (int s = 0; s < segs; s++)
                {
                    float t0 = (float)s / segs;
                    float t1 = (float)(s + 1) / segs;

                    UIVertex bl = LerpVert(v0, v3, t0);
                    UIVertex tl = LerpVert(v1, v2, t0);
                    UIVertex tr = LerpVert(v1, v2, t1);
                    UIVertex br = LerpVert(v0, v3, t1);

                    bl.position = BendPoint(bl.position, localTf, canvasTf, r);
                    tl.position = BendPoint(tl.position, localTf, canvasTf, r);
                    tr.position = BendPoint(tr.position, localTf, canvasTf, r);
                    br.position = BendPoint(br.position, localTf, canvasTf, r);

                    _outputVerts.Add(bl);
                    _outputVerts.Add(tl);
                    _outputVerts.Add(tr);
                    _outputVerts.Add(tr);
                    _outputVerts.Add(br);
                    _outputVerts.Add(bl);
                }
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(_outputVerts);
        }

        private void OnPreRenderTMP(TMP_TextInfo textInfo)
        {
            if (!IsActive() || textInfo == null)
                return;

            if (_rootCanvas == null)
                _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas == null)
                return;

            Transform canvasTf = _rootCanvas.transform;
            Transform localTf = transform;
            float r = Mathf.Max(200f, curveRadius);

            for (int m = 0; m < textInfo.meshInfo.Length; m++)
            {
                TMP_MeshInfo meshInfo = textInfo.meshInfo[m];
                Vector3[] verts = meshInfo.vertices;
                if (verts == null) continue;

                int count = meshInfo.vertexCount;
                for (int i = 0; i < count; i++)
                {
                    verts[i] = BendPoint(verts[i], localTf, canvasTf, r);
                }
            }
        }

        private static Vector3 BendPoint(Vector3 localPos, Transform localTf, Transform canvasTf, float radius)
        {
            Vector3 worldPos = localTf.TransformPoint(localPos);
            Vector3 canvasPos = canvasTf.InverseTransformPoint(worldPos);

            float theta = canvasPos.x / radius;
            canvasPos.x = radius * Mathf.Sin(theta);
            canvasPos.z -= radius * (1f - Mathf.Cos(theta));

            Vector3 bentWorld = canvasTf.TransformPoint(canvasPos);
            return localTf.InverseTransformPoint(bentWorld);
        }

        private static UIVertex LerpVert(UIVertex a, UIVertex b, float t)
        {
            UIVertex v = new UIVertex();
            v.position = Vector3.Lerp(a.position, b.position, t);
            v.normal = Vector3.Lerp(a.normal, b.normal, t);
            v.tangent = Vector4.Lerp(a.tangent, b.tangent, t);
            v.color = Color32.Lerp(a.color, b.color, t);
            v.uv0 = Vector4.Lerp(a.uv0, b.uv0, t);
            v.uv1 = Vector4.Lerp(a.uv1, b.uv1, t);
            v.uv2 = Vector4.Lerp(a.uv2, b.uv2, t);
            v.uv3 = Vector4.Lerp(a.uv3, b.uv3, t);
            return v;
        }
    }
}
