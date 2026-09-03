using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AiCharacterKit.Core;
using NUnit.Framework;
using RogueDungeonLab;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CodexRemix1.Game.Tests.PlayMode
{
    public sealed class M3EmergencyGateTraversalPlayModeTests
    {
        private EditorInputTestScope inputScope;

        // 검증용 입력 정책은 다음 테스트나 사용자 Play Mode로 전달하지 않습니다.
        [TearDown]
        public void TearDown()
        {
            inputScope?.Dispose();
            inputScope = null;
        }

        // 새 M2 Scene의 실제 Baked 메시·충돌체·플레이어가 준비될 때까지 기다립니다.
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            inputScope = new EditorInputTestScope();
            yield return SceneManager.LoadSceneAsync("M2_EchoVault");
            for (int frame = 0; frame < 240; frame++)
            {
                var bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
                if (bootstrap != null && bootstrap.IsReady)
                {
                    Object.FindAnyObjectByType<GameFlowController>().StartMissionImmediately();
                    yield return null;
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("Emergency gate Stage did not become ready.");
        }

        // 닫힌 문이 이동·대시를 막고 NORA 개방 후 실제 입력으로 통과하며 문틀은 정지하는지 검사합니다.
        [UnityTest]
        public IEnumerator ClosedGate_BlocksMovementAndDashThenOnlyPanelOpensForTraversal()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            NoraPresentationDriver nora = Object.FindAnyObjectByType<NoraPresentationDriver>();
            DungeonSpawnIdentity identity = bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.EmergencyGateStableId);
            VaultDoor gate = identity.GetComponent<VaultDoor>();
            Vector3 stablePosition = identity.transform.position;
            Quaternion stableRotation = identity.transform.rotation;
            Transform pillar = identity.GetComponent<HeroVisualController>().ModelRoot.GetComponentsInChildren<Transform>()
                .First(part => part.name.StartsWith("Frame_Pillar"));
            Vector3 pillarPosition = pillar.position;
            nora.SetPanelOpen(false);
            player.TeleportTo(stablePosition + Vector3.back * 1.8f + Vector3.up * 0.2f);
            Physics.SyncTransforms();
            Assert.That(Physics.Linecast(stablePosition + new Vector3(0f, 0.8f, -1.2f),
                stablePosition + new Vector3(0f, 0.8f, 1.2f), out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(hit.collider.transform, Is.SameAs(gate.MovingPanel));
            yield return HoldMovement(Key.W, 0.6f);
            Assert.That(player.transform.position.z, Is.GreaterThan(stablePosition.z - 1.6f), "Movement input was not processed.");
            Assert.That(player.transform.position.z, Is.LessThan(stablePosition.z - 0.4f));
            player.Dash.TryStartDash(Vector3.forward);
            yield return HoldMovement(Key.W, 0.3f);
            Assert.That(player.transform.position.z, Is.LessThan(stablePosition.z - 0.4f), "Dash crossed a closed gate.");

            foreach (DungeonSpawnIdentity relay in bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey))
                relay.GetComponent<RelayGimmick>().CompleteActivation();
            bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.VaultCoreStableId).GetComponent<VaultCoreObjective>().Acquire();
            Task<NpcActionResult> request = nora.SubmitQuickCommandAsync(NoraActionIds.OpenEmergencyGate);
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!request.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(request.IsCompleted, Is.True, "Gate request timed out.");
            Assert.That(request.Result.Status, Is.EqualTo(NpcActionStatus.Succeeded));
            deadline = Time.realtimeSinceStartup + 5f;
            while (!gate.IsFullyOpen && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(gate.IsFullyOpen, Is.True);
            Assert.That(identity.transform.position, Is.EqualTo(stablePosition));
            Assert.That(Quaternion.Angle(identity.transform.rotation, stableRotation), Is.LessThan(0.01f));
            Assert.That(pillar.position, Is.EqualTo(pillarPosition));
            Assert.That(gate.RetractingVisual.localScale.y, Is.LessThan(0.04f));
            Assert.That(gate.MovingPanel.localScale, Is.EqualTo(Vector3.one));
            Assert.That(gate.MovingPanel.GetComponent<BoxCollider>().size.y, Is.EqualTo(2.6f));
            Assert.That(gate.RetractingVisual.GetComponentsInChildren<Renderer>()
                .Max(renderer => renderer.bounds.max.y), Is.LessThan(stablePosition.y + 3.22f));
            Physics.SyncTransforms();
            bool stillBlocked = Physics.Linecast(stablePosition + new Vector3(0f, 0.8f, -1.2f),
                stablePosition + new Vector3(0f, 0.8f, 1.2f), out RaycastHit openHit, ~0, QueryTriggerInteraction.Ignore);
            Assert.That(stillBlocked, Is.False, openHit.collider != null ? openHit.collider.name : "Open gate clearance");
            yield return HoldMovement(Key.W, 0.75f);
            Assert.That(player.transform.position.z, Is.GreaterThan(stablePosition.z + 1.5f),
                "Open traversal: panel=" + gate.MovingPanel.position + ", player=" + player.transform.position +
                ", suppressed=" + player.IsExternalInputSuppressed + ", failed=" + MissionDirector.Instance.HasFailed +
                ", health=" + player.GetComponent<DamageReceiver>().CurrentHealth);
        }

        // NORA가 없는 상태에서 코어 옆부터 추출구까지 닫힌 문을 우회해 실제 CharacterController로 이동합니다.
        [UnityTest]
        public IEnumerator MissingNora_ClosedGateStillAllowsPhysicalCoreToExtractionRoute()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            Object.Destroy(Object.FindAnyObjectByType<NoraPresentationDriver>().gameObject);
            yield return null;
            // 전투 난이도가 아닌 동선/충돌 검수이므로 적은 경직시키되 모든 차단 Collider를 유지합니다.
            foreach (SecurityTurret turret in Object.FindObjectsByType<SecurityTurret>())
                turret.Stun(600f);
            foreach (PatrolOrb orb in Object.FindObjectsByType<PatrolOrb>())
                orb.Stun(600f);
            foreach (LaserGrid laser in Object.FindObjectsByType<LaserGrid>())
            {
                laser.SetActiveState(false);
                laser.enabled = false;
            }
            foreach (DungeonSpawnIdentity relay in bootstrap.ContentBinder.FindByContentKey(EchoVaultStageContract.RelayKey))
                relay.GetComponent<RelayGimmick>().CompleteActivation();
            bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.VaultCoreStableId).GetComponent<VaultCoreObjective>().Acquire();

            DungeonBlueprint blueprint = bootstrap.CurrentStage.Blueprint;
            Vector2Int start = blueprint.exit;
            DungeonSpawnRecord extraction = blueprint.spawns.Find(spawn => spawn.spawnId == EchoVaultStageContract.ExtractionStableId);
            player.TeleportTo(CellWorld(bootstrap, start) + Vector3.up * 0.2f);
            Physics.SyncTransforms();
            List<Vector2Int> path = FindPhysicalPath(bootstrap, player, start, extraction.cell);
            Assert.That(path.Count, Is.GreaterThan(2));
            CollectionAssert.DoesNotContain(path, new Vector2Int(32, 20));
            CharacterController controller = player.GetComponent<CharacterController>();
            float movedDistance = 0f;
            foreach (Vector2Int cell in path)
            {
                Vector3 target = CellWorld(bootstrap, cell) + Vector3.up * 0.2f;
                int steps = 0;
                while (Vector3.Distance(player.transform.position, target) > 0.07f && steps++ < 90)
                {
                    Vector3 before = player.transform.position;
                    controller.Move(Vector3.ClampMagnitude(target - before, 0.15f));
                    movedDistance += Vector3.Distance(before, player.transform.position);
                    yield return null;
                }
                Assert.That(Vector3.Distance(player.transform.position, target), Is.LessThanOrEqualTo(0.07f), "Blocked at " + cell);
            }
            Assert.That(movedDistance, Is.GreaterThan(100f));
            Assert.That(Object.FindAnyObjectByType<NoraPresentationDriver>(), Is.Null);
            VaultDoor gate = bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.EmergencyGateStableId).GetComponent<VaultDoor>();
            Assert.That(gate.IsOpen, Is.False);
            // 이동 프레임과 별개인 다음 물리 스텝에서 실제 추출 Trigger 진입을 처리합니다.
            float extractionDeadline = Time.realtimeSinceStartup + 2f;
            while (MissionDirector.Instance.Phase != MissionPhase.FinalChoice && Time.realtimeSinceStartup < extractionDeadline)
                yield return new WaitForFixedUpdate();
            BoxCollider trigger = bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.ExtractionStableId)
                .GetComponent<BoxCollider>();
            Assert.That(Object.FindAnyObjectByType<MissionDirector>().Phase, Is.EqualTo(MissionPhase.FinalChoice),
                "Extraction trigger: player=" + player.transform.position + ", bounds=" + trigger.bounds +
                ", isTrigger=" + trigger.isTrigger + ", active=" + trigger.enabled + ", failed=" + MissionDirector.Instance.HasFailed);
        }

        // 가상 키보드를 사용해 실제 Gameplay/Move와 드론 이동 로직을 지정 시간 동안 실행합니다.
        private static IEnumerator HoldMovement(Key key, float seconds)
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>("EmergencyGateMovementKeyboard");
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                InputSystem.Update();
                float end = Time.realtimeSinceStartup + seconds;
                while (Time.realtimeSinceStartup < end)
                    yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                yield return null;
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        // cell 중심을 Blueprint의 미터 좌표와 실제 Stage 루트를 사용해 월드 좌표로 변환합니다.
        private static Vector3 CellWorld(DungeonStageBootstrap bootstrap, Vector2Int cell)
        {
            DungeonGridRecord grid = bootstrap.CurrentStage.Blueprint.grid;
            Vector3 local = new Vector3((cell.x - (grid.width - 1) * 0.5f) * grid.cellSize,
                0f, (cell.y - (grid.depth - 1) * 0.5f) * grid.cellSize);
            return bootstrap.CurrentStage.Root.transform.TransformPoint(local);
        }

        // 현재 실제 충돌체와 드론 반경을 반영해 통행 가능한 셀만으로 대체 경로를 찾습니다.
        private static List<Vector2Int> FindPhysicalPath(
            DungeonStageBootstrap bootstrap, PlayerDroneController player, Vector2Int start, Vector2Int destination)
        {
            var walkable = new HashSet<Vector2Int>();
            foreach (DungeonCellRecord cell in bootstrap.CurrentStage.Blueprint.cells)
            {
                Vector3 center = CellWorld(bootstrap, cell.coordinate) + Vector3.up * 0.8f;
                Collider[] hits = Physics.OverlapCapsule(center - Vector3.up * 0.05f, center + Vector3.up * 0.05f,
                    0.57f, ~0, QueryTriggerInteraction.Ignore);
                if (hits.All(hit => hit.transform.IsChildOf(player.transform)))
                    walkable.Add(cell.coordinate);
            }
            Assert.That(walkable.Contains(start) && walkable.Contains(destination), Is.True, "Route endpoint is physically occupied.");
            var parent = new Dictionary<Vector2Int, Vector2Int> { { start, start } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            while (queue.Count > 0 && !parent.ContainsKey(destination))
            {
                Vector2Int current = queue.Dequeue();
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = current + direction;
                    if (walkable.Contains(next) && !parent.ContainsKey(next))
                    {
                        parent.Add(next, current);
                        queue.Enqueue(next);
                    }
                }
            }
            Assert.That(parent.ContainsKey(destination), Is.True, "Closed gate has no physical alternate route.");
            var path = new List<Vector2Int>();
            for (Vector2Int cell = destination; cell != start; cell = parent[cell])
                path.Add(cell);
            path.Reverse();
            return path;
        }
    }
}
