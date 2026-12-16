using UnityEngine;
using Photon.Pun;
using System.Collections;
using Photon.Realtime;
using System.Collections.Generic;
using UnityEngine.Rendering;

public class PlayerTeamHighlight : MonoBehaviourPunCallbacks
{
    [Header("Highlight Materials")]
    public Material allyMaterial;
    public Material enemyMaterial;

    [Header("Renderers")]
    public Renderer[] playerRenderers;

    private readonly Dictionary<Renderer, Material[]> originalMaterials = new Dictionary<Renderer, Material[]>();
    private readonly List<GameObject> overlayObjects = new List<GameObject>();

    private void Start()
    {
        if (photonView.IsMine) return;

        if (playerRenderers == null || playerRenderers.Length == 0)
        {
            playerRenderers = GetComponentsInChildren<Renderer>(true);
        }

        StartCoroutine(WaitForTeamDataAndHighlight());
    }

    private IEnumerator WaitForTeamDataAndHighlight()
    {
        while (!PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey("Team") || 
               !photonView.Owner.CustomProperties.ContainsKey("Team"))
        {
            yield return null;
        }

        string myTeam = (string)PhotonNetwork.LocalPlayer.CustomProperties["Team"];
        string targetTeam = (string)photonView.Owner.CustomProperties["Team"];

        Material matToApply = (myTeam == targetTeam) ? allyMaterial : enemyMaterial;

        if (matToApply != null)
        {
            foreach (Renderer rend in playerRenderers)
            {
                if (rend == null || rend is ParticleSystemRenderer) continue;

                ApplyHighlight(rend, matToApply);
            }
        }
    }

    private void ApplyHighlight(Renderer originalRend, Material overlayMat)
    {
        Mesh mesh = null;
        if (originalRend is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
        else if (originalRend is MeshRenderer && originalRend.TryGetComponent(out MeshFilter filter)) mesh = filter.sharedMesh;
        if (mesh == null) return;

        // Unity draws surplus materials on the last submesh. For a single-submesh
        // body this keeps the same overlay without a second skinned renderer.
        Material[] materials = originalRend.sharedMaterials;
        if (mesh.subMeshCount == 1 && materials.Length == 1)
        {
            originalMaterials.Add(originalRend, materials);
            originalRend.sharedMaterials = new[] { materials[0], overlayMat };
            return;
        }

        GameObject overlayObj = new GameObject("Overlay_" + originalRend.gameObject.name);
        overlayObjects.Add(overlayObj);
        overlayObj.layer = originalRend.gameObject.layer;
        overlayObj.transform.SetParent(originalRend.transform, false);
        overlayObj.transform.localPosition = Vector3.zero;
        overlayObj.transform.localRotation = Quaternion.identity;
        overlayObj.transform.localScale = Vector3.one;

        if (originalRend is SkinnedMeshRenderer smr)
        {
            SkinnedMeshRenderer overlaySmr = overlayObj.AddComponent<SkinnedMeshRenderer>();
            
            overlaySmr.sharedMesh = smr.sharedMesh;
            overlaySmr.rootBone = smr.rootBone;
            overlaySmr.bones = smr.bones;
            overlaySmr.localBounds = smr.localBounds;
            overlaySmr.quality = smr.quality;
            overlaySmr.updateWhenOffscreen = smr.updateWhenOffscreen;
            
            Material[] overlayMats = new Material[smr.sharedMaterials.Length];
            for (int i = 0; i < overlayMats.Length; i++) 
            {
                overlayMats[i] = overlayMat;
            }
            overlaySmr.sharedMaterials = overlayMats;
            ConfigureOverlay(overlaySmr, originalRend);
        }
        
        else if (originalRend is MeshRenderer mr)
        {
            MeshFilter mf = originalRend.GetComponent<MeshFilter>();
            if (mf != null)
            {
                MeshFilter overlayMf = overlayObj.AddComponent<MeshFilter>();
                overlayMf.sharedMesh = mf.sharedMesh;

                MeshRenderer overlayMr = overlayObj.AddComponent<MeshRenderer>();
                
                Material[] overlayMats = new Material[mr.sharedMaterials.Length];
                for (int i = 0; i < overlayMats.Length; i++) 
                {
                    overlayMats[i] = overlayMat;
                }
                overlayMr.sharedMaterials = overlayMats;
                ConfigureOverlay(overlayMr, originalRend);
            }
        }
    }

    private static void ConfigureOverlay(Renderer overlay, Renderer original)
    {
        overlay.enabled = original.enabled;
        overlay.renderingLayerMask = original.renderingLayerMask;
        overlay.shadowCastingMode = ShadowCastingMode.Off;
        overlay.receiveShadows = false;
        overlay.lightProbeUsage = LightProbeUsage.Off;
        overlay.reflectionProbeUsage = ReflectionProbeUsage.Off;
        overlay.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
    }

    private void OnDestroy()
    {
        foreach (var entry in originalMaterials)
            if (entry.Key != null) entry.Key.sharedMaterials = entry.Value;

        foreach (GameObject overlay in overlayObjects)
            if (overlay != null) Destroy(overlay);
    }
}
