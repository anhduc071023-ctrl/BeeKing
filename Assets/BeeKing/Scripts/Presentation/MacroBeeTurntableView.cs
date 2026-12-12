using UnityEngine;
using UnityEngine.Rendering.Universal;
using BeeKing.Data;

namespace BeeKing.Presentation
{
    public sealed class MacroBeeTurntableView : MonoBehaviour
    {
        public BeeKingAssetRegistry registry;
        public RenderTexture targetTexture;
        Camera turntableCam;
        Transform stageRoot;
        Transform modelHolder;
        float yaw = 68f;

        bool showingEnemy;
        BeeRole shownRole = (BeeRole)(-1);
        MutationId shownMutation = (MutationId)(-1);
        ThreatType shownEnemy = (ThreatType)(-1);

        public void Initialize(BeeKingAssetRegistry reg)
        {
            registry = reg;
            if (!targetTexture)
            {
                targetTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
                targetTexture.name = "MacroTurntableRT";
                targetTexture.Create();
            }

            if (stageRoot) BeeKingDefs.SafeDestroy(stageRoot.gameObject);
            var rootGo = new GameObject("MacroTurntableStage");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.position = new Vector3(0f, -200f, 0f);
            stageRoot = rootGo.transform;

            var camGo = new GameObject("TurntableCamera");
            camGo.transform.SetParent(stageRoot, false);
            camGo.transform.localPosition = new Vector3(0f, 0.72f, -2.52f);
            camGo.transform.LookAt(stageRoot.position + Vector3.up * 0.06f);
            turntableCam = camGo.AddComponent<Camera>();
            turntableCam.targetTexture = targetTexture;
            turntableCam.clearFlags = CameraClearFlags.SolidColor;
            turntableCam.backgroundColor = new Color(0.11f, 0.09f, 0.07f, 1f);
            turntableCam.fieldOfView = 35f;
            turntableCam.enabled = false;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var key = new GameObject("TurntableKeyLight").AddComponent<Light>();
            key.transform.SetParent(stageRoot, false);
            key.transform.localPosition = new Vector3(1.5f, 2.2f, -1.8f);
            key.type = LightType.Point;
            key.color = new Color(1f, 0.90f, 0.68f);
            key.intensity = 6.0f;
            key.range = 9f;

            var rim = new GameObject("TurntableRimLight").AddComponent<Light>();
            rim.transform.SetParent(stageRoot, false);
            rim.transform.localPosition = new Vector3(-1.4f, 1.2f, 1.8f);
            rim.type = LightType.Point;
            rim.color = new Color(0.45f, 0.80f, 0.74f);
            rim.intensity = 3.8f;
            rim.range = 9f;
        }

        public void Show(BeeRole role, MutationId mut)
        {
            if (!showingEnemy && shownRole == role && shownMutation == mut && modelHolder) return;
            showingEnemy = false;
            shownRole = role;
            shownMutation = mut;
            if (modelHolder) BeeKingDefs.SafeDestroy(modelHolder.gameObject);

            var prefab = registry.GetBeePrefab(role);
            if (!prefab) return;
            modelHolder = registry.InstantiateCombatBee(role, stageRoot, Vector3.zero, 1.34f, Quaternion.identity);
            if (mut != MutationId.None && !BeeKingAssetRegistry.IsBespokeForwardBee(role))
            {
                var mutPrefab = registry.GetMutationPrefab(mut);
                if (mutPrefab && modelHolder)
                    BeeKingAssetRegistry.InstantiateNormalized(mutPrefab, modelHolder, new Vector3(0f, 0.22f, -0.05f), 0.45f, Quaternion.identity);
            }
            if (modelHolder) modelHolder.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
            RenderNow();
        }

        public void SetYaw(float degrees)
        {
            yaw = degrees;
            if (modelHolder) modelHolder.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
            RenderNow();
        }

        public void ShowEnemy(ThreatType threat)
        {
            if (showingEnemy && shownEnemy == threat && modelHolder) return;
            showingEnemy = true;
            shownEnemy = threat;
            if (modelHolder) BeeKingDefs.SafeDestroy(modelHolder.gameObject);

            var prefab = registry.GetThreatPrefab(threat);
            if (!prefab) return;
            modelHolder = BeeKingAssetRegistry.InstantiateNormalized(prefab, stageRoot, Vector3.zero, 1.32f, Quaternion.identity);
            var motion = modelHolder ? modelHolder.GetComponentInChildren<FlowerKingdom.InsectMotion>() : null;
            if (motion) motion.demoCycle = true;
            if (modelHolder) modelHolder.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
            RenderNow();
        }

        public void RotateByDrag(float deltaX)
        {
            yaw += deltaX * 0.45f;
            if (modelHolder) modelHolder.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
            RenderNow();
        }

        public void RenderNow()
        {
            if (turntableCam && targetTexture)
                turntableCam.Render();
        }
    }
}
