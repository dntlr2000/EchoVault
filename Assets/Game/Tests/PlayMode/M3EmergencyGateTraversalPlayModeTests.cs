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

        // 문 로컬 축으로 폐쇄 양방향 이동·대시 차단과 NORA 개방 후 왕복 통과·고정 문틀을 검사합니다.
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
            Vector3 passageForward = identity.transform.forward;
            Key forwardKey = MovementKey(passageForward);
            Key reverseKey = MovementKey(-passageForward);
            Transform pillar = identity.GetComponent<HeroVisualController>().ModelRoot.GetComponentsInChildren<Transform>()
                .First(part => part.name.StartsWith("Frame_Pillar"));
            Vector3 pillarPosition = pillar.position;
            nora.SetPanelOpen(false);
            player.TeleportTo(stablePosition - passageForward * 1.8f + Vector3.up * 0.2f);
            Physics.SyncTransforms();
            Vector3 castStart = stablePosition + Vector3.up * 0.8f - passageForward * 1.2f;
            Vector3 castEnd = stablePosition + Vector3.up * 0.8f + passageForward * 1.2f;
            Assert.That(Physics.Linecast(castStart, castEnd, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(hit.collider.transform, Is.SameAs(gate.MovingPanel));
            yield return HoldMovement(forwardKey, 0.6f);
            Assert.That(Vector3.Dot(player.transform.position - stablePosition, passageForward), Is.GreaterThan(-1.6f), "Movement input was not processed.");
            Assert.That(Vector3.Dot(player.transform.position - stablePosition, passageForward), Is.LessThan(-0.4f));
            Assert.That(player.Dash.TryStartDash(passageForward), Is.True);
            yield return HoldMovement(forwardKey, 0.3f);
            Assert.That(Vector3.Dot(player.transform.position - stablePosition, passageForward), Is.LessThan(-0.4f), "Dash crossed a closed gate.");
            player.TeleportTo(stablePosition + passageForward * 1.8f + Vector3.up * 0.2f);
            yield return HoldMovement(reverseKey, 0.6f);
            Assert.That(Vector3.Dot(player.transform.position - stablePosition, passageForward), Is.InRange(0.4f, 1.6f),
                "Reverse movement must reach and stop at the closed panel.");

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
            // 반대편 차단을 검사한 드론 자신은 열린 통로의 고정 장애물로 계산하지 않습니다.
            RaycastHit openHit = Physics.RaycastAll(castStart, passageForward, Vector3.Distance(castStart, castEnd),
                ~0, QueryTriggerInteraction.Ignore).FirstOrDefault(candidate => !candidate.collider.transform.IsChildOf(player.transform));
            bool stillBlocked = openHit.collider != null;
            Assert.That(stillBlocked, Is.False, openHit.collider != null ? openHit.collider.name : "Open gate clearance");
            player.TeleportTo(stablePosition - passageForward * 1.8f + Vector3.up * 0.2f);
            yield return HoldMovement(forwardKey, 0.75f);
            Assert.That(Vector3.Dot(player.transform.position - stablePosition, passageForward), Is.GreaterThan(1.5f),
                "Open traversal: panel=" + gate.MovingPanel.position + ", player=" + player.transform.position +
                ", suppressed=" + player.IsExternalInputSuppressed + ", failed=" + MissionDirector.Instance.HasFailed +
                ", health=" + player.GetComponent<DamageReceiver>().CurrentHealth);
            yield return HoldMovement(reverseKey, 1f);
            Assert.That(Vector3.Dot(player.transform.position - stablePosition, passageForward), Is.LessThan(-1.5f),
                "Reverse gameplay input must return through the open gate without teleporting.");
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
            Vector2Int gateCell = blueprint.spawns.Find(spawn => spawn.spawnId == EchoVaultStageContract.EmergencyGateStableId).cell;
            CollectionAssert.DoesNotContain(path, gateCell);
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
            Assert.That(movedDistance, Is.GreaterThan(260f), "The relocated gate's lower-room detour must be physically traversable.");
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

        // H-05 비상문 양쪽과 인접 통로에서 최종 카메라 시선이 실제 Walls 충돌체에 가려지지 않는지 검사합니다.
        [UnityTest]
        public IEnumerator EmergencyGateApproaches_KeepDroneSightlineClearOfWalls()
        {
            DungeonStageBootstrap bootstrap = Object.FindAnyObjectByType<DungeonStageBootstrap>();
            PlayerDroneController player = Object.FindAnyObjectByType<PlayerDroneController>();
            TopDownCameraController cameraController = Object.FindAnyObjectByType<TopDownCameraController>();
            DungeonSpawnIdentity gateIdentity =
                bootstrap.ContentBinder.FindByStableId(EchoVaultStageContract.EmergencyGateStableId);
            Vector3 passageForward = gateIdentity.transform.forward;
            Vector3 passageRight = gateIdentity.transform.right;
            Vector3[] approachOffsets =
            {
                -passageForward * 1.8f,
                passageForward * 1.8f,
                -passageForward * 4.5f,
                passageForward * 4.5f,
                -passageForward * 1.8f + passageRight * 2.2f,
                passageForward * 1.8f - passageRight * 2.2f
            };

            Assert.That(cameraController, Is.Not.Null);
            foreach (Vector3 approachOffset in approachOffsets)
            {
                player.TeleportTo(gateIdentity.transform.position + approachOffset + Vector3.up * 0.2f);
                Physics.SyncTransforms();
                cameraController.SnapToTarget();
                yield return null;
                yield return null;
                Assert.That(cameraController.IsEffectiveViewOccluded, Is.False,
                    "Wall still occludes the drone at approach offset " + approachOffset +
                    "; camera offset=" + cameraController.EffectiveOffset +
                    ", blend=" + cameraController.OcclusionBlend);
            }
        }

        // 회전된 문 통로의 월드 축과 일치하는 실제 Gameplay 이동 키를 선택합니다.
        private static Key MovementKey(Vector3 direction)
        {
            return Mathf.Abs(direction.x) > Mathf.Abs(direction.z)
                ? (direction.x > 0f ? Key.D : Key.A)
                : (direction.z > 0f ? Key.W : Key.S);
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
