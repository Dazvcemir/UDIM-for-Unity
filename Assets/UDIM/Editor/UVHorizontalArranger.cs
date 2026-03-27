using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public class UVHorizontalArranger : EditorWindow
{
    private GameObject targetRoot;
    private List<MeshEntry> meshEntries = new List<MeshEntry>();
    private int selectedUVChannel = 0;
    private readonly string[] uvChannels = { "UV0", "UV1", "UV2", "UV3", "UV4" };
    private Vector2 scrollPos;

    private Dictionary<Mesh, Vector2[]> originalUVData = new Dictionary<Mesh, Vector2[]>();

    [MenuItem("Tools/UV横向排列 (树形选择Mesh)")]
    public static void ShowWindow()
    {
        GetWindow<UVHorizontalArranger>("UV横向排列工具");
    }

    private void OnGUI()
    {
        GUILayout.Space(8);
        EditorGUILayout.LabelField("UV 横向排列工具（树形勾选Mesh）", EditorStyles.boldLabel);
        GUILayout.Space(5);

        // 选择目标根物体
        GameObject newTarget = (GameObject)EditorGUILayout.ObjectField("目标模型", targetRoot, typeof(GameObject), true);
        if (newTarget != targetRoot)
        {
            targetRoot = newTarget;
            RefreshMeshList();
        }

        // UV通道选择
        selectedUVChannel = EditorGUILayout.Popup("选择 UV 通道", selectedUVChannel, uvChannels);
        GUILayout.Space(5);

        // 树形 Mesh 列表
        EditorGUILayout.LabelField("可编辑 Mesh 列表（勾选执行）：");
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos, GUILayout.Height(220));
        {
            if (meshEntries.Count == 0)
                EditorGUILayout.HelpBox("未选择模型或无Mesh", MessageType.Info);
            else
                DrawMeshTree();
        }
        EditorGUILayout.EndScrollView();

        GUILayout.Space(8);
        using (new EditorGUI.DisabledScope(!meshEntries.Any(x => x.enabled)))
        {
            if (GUILayout.Button("执行 UV 横向排列"))
                Execute();

            if (GUILayout.Button("恢复选中Mesh的原始 UV") && originalUVData.Count > 0)
                Restore();
        }

        GUILayout.Space(5);
        EditorGUILayout.HelpBox(
            "• 排序规则：先按 V(Y) → 再按 U(X)\n" +
            "• 自动跳过空象限\n" +
            "• 保留象限内UV完整细节", MessageType.Info);
    }

    // 刷新Mesh列表
    private void RefreshMeshList()
    {
        meshEntries.Clear();
        if (targetRoot == null) return;

        // 收集所有 SkinnedMeshRenderer
        var skinnedMeshes = targetRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var smr in skinnedMeshes)
        {
            if (smr.sharedMesh == null) continue;
            meshEntries.Add(new MeshEntry
            {
                mesh = smr.sharedMesh,
                path = GetPath(smr.transform),
                enabled = true,
                isSkinned = true
            });
        }

        // 收集所有 MeshFilter
        var meshFilters = targetRoot.GetComponentsInChildren<MeshFilter>(true);
        foreach (var mf in meshFilters)
        {
            if (mf.sharedMesh == null) continue;
            meshEntries.Add(new MeshEntry
            {
                mesh = mf.sharedMesh,
                path = GetPath(mf.transform),
                enabled = true,
                isSkinned = false
            });
        }

        // 去重
        meshEntries = meshEntries.GroupBy(m => m.mesh).Select(g => g.First()).ToList();
    }

    // 绘制树形勾选列表
    private void DrawMeshTree()
    {
        foreach (var entry in meshEntries)
        {
            EditorGUILayout.BeginHorizontal();
            {
                bool before = entry.enabled;
                entry.enabled = EditorGUILayout.Toggle(entry.enabled, GUILayout.Width(20));

                string type = entry.isSkinned ? "[SkinnedMesh]" : "[Mesh]";
                string text = $"{type} {entry.mesh.name}";
                EditorGUILayout.LabelField(text, GUILayout.MinWidth(200));
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    // 执行 UV 排列
    private void Execute()
    {
        originalUVData.Clear();
        var selectedMeshes = meshEntries.Where(x => x.enabled && x.mesh != null).Select(x => x.mesh).ToList();

        foreach (var mesh in selectedMeshes)
        {
            Vector2[] uv = GetUVChannel(mesh, selectedUVChannel);
            if (uv == null || uv.Length == 0) continue;

            // 备份
            if (!originalUVData.ContainsKey(mesh))
                originalUVData[mesh] = uv;

            Vector2[] newUV = new Vector2[uv.Length];

            // 收集象限
            HashSet<Vector2Int> quadSet = new HashSet<Vector2Int>();
            foreach (var u in uv)
            {
                int qx = Mathf.FloorToInt(u.x);
                int qy = Mathf.FloorToInt(u.y);
                quadSet.Add(new Vector2Int(qx, qy));
            }

            // 排序：先 Y → 后 X
            var sortedQuads = quadSet.OrderBy(q => q.y).ThenBy(q => q.x).ToList();
            var quadMap = new Dictionary<Vector2Int, int>();
            for (int i = 0; i < sortedQuads.Count; i++)
                quadMap[sortedQuads[i]] = i;

            // 生成新 UV
            for (int i = 0; i < uv.Length; i++)
            {
                Vector2 original = uv[i];
                int qx = Mathf.FloorToInt(original.x);
                int qy = Mathf.FloorToInt(original.y);
                var key = new Vector2Int(qx, qy);

                if (!quadMap.TryGetValue(key, out int idx))
                {
                    newUV[i] = original;
                    continue;
                }

                float uRel = original.x - qx;
                float vRel = original.y - qy;
                newUV[i] = new Vector2(idx + uRel, vRel);
            }

            SetUVChannel(mesh, selectedUVChannel, newUV);
            EditorUtility.SetDirty(mesh);
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("完成", $"已处理 {selectedMeshes.Count} 个Mesh", "确定");
    }

    // 恢复 UV
    private void Restore()
    {
        int count = 0;
        foreach (var pair in originalUVData)
        {
            if (pair.Key != null)
            {
                SetUVChannel(pair.Key, selectedUVChannel, pair.Value);
                EditorUtility.SetDirty(pair.Key);
                count++;
            }
        }

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("恢复", $"已恢复 {count} 个Mesh原始UV", "确定");
    }

    // 获取物体路径
    private string GetPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null && t.parent != targetRoot.transform)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }
        return path;
    }

    // 获取 UV 通道
    private Vector2[] GetUVChannel(Mesh mesh, int channel)
    {
        return channel switch
        {
            0 => mesh.uv,
            1 => mesh.uv2,
            2 => mesh.uv3,
            3 => mesh.uv4,
            4 => mesh.uv5,
            _ => mesh.uv
        };
    }

    // 设置 UV 通道
    private void SetUVChannel(Mesh mesh, int channel, Vector2[] uvData)
    {
        switch (channel)
        {
            case 0: mesh.uv = uvData; break;
            case 1: mesh.uv2 = uvData; break;
            case 2: mesh.uv3 = uvData; break;
            case 3: mesh.uv4 = uvData; break;
            case 4: mesh.uv5 = uvData; break;
        }
    }

    // Mesh 条目结构
    [System.Serializable]
    private class MeshEntry
    {
        public Mesh mesh;
        public string path;
        public bool enabled;
        public bool isSkinned;
    }
}