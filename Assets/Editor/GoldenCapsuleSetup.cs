using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

static class GoldenCapsuleSetup
{
    [InitializeOnLoadMethod]
    static void OnLoad()
    {
        EditorApplication.delayCall += () =>
        {
            const string key = "GoldenCapsuleSetupOnce_2319";
            if (SessionState.GetBool(key, false) || System.Diagnostics.Process.GetCurrentProcess().Id != 4084) return;
            SessionState.SetBool(key, true);
            if (SceneManager.GetActiveScene().path == "" && !EditorApplication.isPlayingOrWillChangePlaymode)
                Configure(false);
        };
    }

    [MenuItem("Tools/Set Up Golden Capsule")]
    static void Run() => Configure(true);

    static bool IsCapsule(MeshFilter mesh)
    {
        return mesh && mesh.sharedMesh && mesh.sharedMesh.name == "Capsule"
            && !mesh.GetComponentInParent<FirstPersonController>() && !mesh.CompareTag("Player");
    }

    static bool IsGold(MeshFilter mesh)
    {
        var mat = mesh.GetComponent<Renderer>()?.sharedMaterial;
        if (mesh.name.ToLowerInvariant().Contains("gold")) return true;
        if (!mat) return false;
        if (mat.name.ToLowerInvariant().Contains("gold")) return true;
        if (!mat.HasProperty("_BaseColor") && !mat.HasProperty("_Color")) return false;
        Color c = mat.color;
        return c.r > .55f && c.g > .3f && c.g <= c.r && c.b < c.g * .55f;
    }

    static void Configure(bool manual)
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || !scene.isLoaded ||
            UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null) return;
        var objects = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>()).ToArray();
        var meshes = objects.Select(t => t.GetComponent<MeshFilter>()).Where(IsCapsule).ToArray();
        var selected = Selection.activeGameObject ? Selection.activeGameObject.GetComponent<MeshFilter>() : null;
        var matches = meshes.Where(IsGold).ToArray();
        var mesh = manual && selected && meshes.Contains(selected) ? selected : matches.Length == 1 ? matches[0] : null;
        if (!mesh) { Debug.LogWarning("Select the golden capsule and use Tools > Set Up Golden Capsule."); return; }
        var go = mesh.gameObject;
        if (go.GetComponent<MoveToPoint>()) return;
        var goal = objects.FirstOrDefault(t => t.name.Replace(" ", "").Equals("PointB", StringComparison.OrdinalIgnoreCase));
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set up golden capsule navigation");
        try
        {
            var agent = go.GetComponent<NavMeshAgent>() ?? Undo.AddComponent<NavMeshAgent>(go);
            Undo.RecordObject(agent, "Fit capsule");
            var bounds = go.GetComponent<Renderer>().bounds;
            agent.baseOffset = go.transform.position.y - bounds.min.y;
            agent.height = bounds.size.y;
            agent.radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            agent.stoppingDistance = .1f;
            var rb = go.GetComponent<Rigidbody>();
            if (rb && !rb.isKinematic) { Undo.RecordObject(rb, "Use agent movement"); rb.isKinematic = true; }
            Vector3 foot = go.transform.position - Vector3.up * agent.baseOffset;
            NavMeshSurface surface = null;
            if (!NavMesh.SamplePosition(foot, out var start, .5f, NavMesh.AllAreas))
            {
                var root = new GameObject("Capsule Navigation");
                Undo.RegisterCreatedObjectUndo(root, "Create navigation");
                surface = Undo.AddComponent<NavMeshSurface>(root);
                surface.ignoreNavMeshAgent = true;
                surface.BuildNavMesh();
                if (!surface.navMeshData || !NavMesh.SamplePosition(foot, out start, .5f, NavMesh.AllAreas))
                    throw new Exception("No walkable ground under the capsule.");
            }
            var path = new NavMeshPath();
            bool found = false;
            for (int i=0; i<(goal ? 1 : 36); i++)
            {
                Vector3 target = goal ? goal.position : start.position + Quaternion.Euler(0, i*30, 0) * Vector3.forward * (6 - 2*(i/12));
                if (!NavMesh.SamplePosition(target, out var end, 1f, NavMesh.AllAreas) ||
                    Vector3.Distance(start.position,end.position) < .5f ||
                    !NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                if (!goal) {
                    goal = new GameObject("Point B").transform;
                    goal.position = end.position;
                    Undo.RegisterCreatedObjectUndo(goal.gameObject, "Create Point B");
                }
                found = true;
                break;
            }
            if (!found) throw new Exception("No complete path to Point B.");
            var mover = Undo.AddComponent<MoveToPoint>(go);
            var fields = new SerializedObject(mover);
            fields.FindProperty("pointB").objectReferenceValue = goal;
            fields.ApplyModifiedProperties();
            if (surface) {
                AssetDatabase.CreateAsset(surface.navMeshData, AssetDatabase.GenerateUniqueAssetPath("Assets/Capsule Navigation.asset"));
                EditorUtility.SetDirty(surface);
            }
            Undo.CollapseUndoOperations(group);
            Debug.Log("Golden capsule path verified: " + go.name + " to " + goal.position,go);
        }
        catch (Exception e) { Undo.RevertAllDownToGroup(group); Debug.LogWarning("Capsule setup cancelled: " + e.Message); }
    }
}
