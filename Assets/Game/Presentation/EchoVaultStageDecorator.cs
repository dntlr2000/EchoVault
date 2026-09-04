using System;
using System.Collections.Generic;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    public sealed class EchoVaultDecorationPlanEntry
    {
        public string DecorationId { get; private set; }
        public EchoVaultDecorationVariant Variant { get; private set; }
        public Vector2Int Cell { get; private set; }
        public EchoVaultDecorationPlacement Placement { get; private set; }
        public Vector3 LocalPosition { get; private set; }
        public Quaternion LocalRotation { get; private set; }
        public float UniformScale { get; private set; }

        // 결정적 Planner가 계산한 시각 배치 하나를 불변 값으로 보존합니다.
        public EchoVaultDecorationPlanEntry(
            string decorationId,
            EchoVaultDecorationVariant variant,
            Vector2Int cell,
            EchoVaultDecorationPlacement placement,
            Vector3 localPosition,
            Quaternion localRotation,
            float uniformScale)
        {
            DecorationId = decorationId;
            Variant = variant;
            Cell = cell;
            Placement = placement;
            LocalPosition = localPosition;
            LocalRotation = localRotation;
            UniformScale = uniformScale;
        }
    }

    public sealed class EchoVaultDecorationPlan
    {
        private readonly List<EchoVaultDecorationPlanEntry> entries;

        public IReadOnlyList<EchoVaultDecorationPlanEntry> Entries { get { return entries; } }
        public string Signature { get; private set; }

        // 정렬된 배치 목록과 재시작 비교용 안정 서명을 함께 보존합니다.
        public EchoVaultDecorationPlan(List<EchoVaultDecorationPlanEntry> plannedEntries, string signature)
        {
            entries = plannedEntries ?? new List<EchoVaultDecorationPlanEntry>();
            Signature = signature ?? string.Empty;
        }
    }

    public sealed class EchoVaultDecorationReport
    {
        public int DecorationCount { get; internal set; }
        public int WallCount { get; internal set; }
        public int RoomEdgeCount { get; internal set; }
        public int FloorInsetCount { get; internal set; }
        public int RendererCount { get; internal set; }
        public string Signature { get; internal set; }
    }

    [DisallowMultipleComponent]
    public sealed class EchoVaultDecorationMarker : MonoBehaviour
    {
        [SerializeField] private string decorationId = string.Empty;
        [SerializeField] private Vector2Int cell;
        [SerializeField] private EchoVaultDecorationPlacement placement;

        public string DecorationId { get { return decorationId; } }
        public Vector2Int Cell { get { return cell; } }
        public EchoVaultDecorationPlacement Placement { get { return placement; } }

        // 런타임 인스턴스에 게임 Stable ID와 분리된 시각 전용 식별 정보를 기록합니다.
        public void Configure(string id, Vector2Int sourceCell, EchoVaultDecorationPlacement sourcePlacement)
        {
            decorationId = id ?? string.Empty;
            cell = sourceCell;
            placement = sourcePlacement;
        }
    }

    public static class EchoVaultDecorationPlanner
    {
        private const uint FnvOffset = 2166136261u;
        private const uint FnvPrime = 16777619u;

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up,
            Vector2Int.right,
            Vector2Int.down,
            Vector2Int.left
        };

        // Blueprint를 수정하지 않고 방 벽·가장자리·바닥 장식의 결정적 배치 목록을 만듭니다.
        public static EchoVaultDecorationPlan CreatePlan(
            DungeonBlueprint blueprint,
            EchoVaultEnvironmentArtProfile profile)
        {
            if (blueprint == null || blueprint.grid == null)
                throw new ArgumentNullException(nameof(blueprint));
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
            profile.ValidateOrThrow();

            var floor = new HashSet<Vector2Int>();
            var roomCells = new List<DungeonCellRecord>();
            for (int index = 0; index < blueprint.cells.Count; index++)
            {
                DungeonCellRecord cell = blueprint.cells[index];
                if (cell == null || (cell.flags & DungeonCellFlags.Floor) == 0)
                    continue;
                floor.Add(cell.coordinate);
                if (!string.IsNullOrEmpty(cell.roomId))
                    roomCells.Add(cell);
            }
            roomCells.Sort(CompareCells);

            HashSet<Vector2Int> reserved = CreateReservedCells(blueprint, profile.ReservedRadiusCells);
            var entries = new List<EchoVaultDecorationPlanEntry>();
            for (int index = 0; index < roomCells.Count && entries.Count < profile.MaximumDecorationCount; index++)
            {
                DungeonCellRecord cell = roomCells[index];
                if (reserved.Contains(cell.coordinate))
                    continue;
                List<int> boundaryDirections = FindBoundaryDirections(cell.coordinate, floor);
                AddWallEntries(blueprint, profile, cell.coordinate, boundaryDirections, entries);
                if (entries.Count >= profile.MaximumDecorationCount)
                    break;
                AddRoomEdgeEntry(blueprint, profile, cell.coordinate, boundaryDirections, entries);
                if (entries.Count >= profile.MaximumDecorationCount)
                    break;
                if (boundaryDirections.Count == 0)
                    AddFloorInsetEntry(blueprint, profile, cell.coordinate, entries);
            }

            if (entries.Count > profile.MaximumDecorationCount)
                entries.RemoveRange(profile.MaximumDecorationCount, entries.Count - profile.MaximumDecorationCount);
            return new EchoVaultDecorationPlan(entries, ComputeSignature(entries));
        }

        // 좌표를 y축 행, x축 열 순서로 고정해 Blueprint 직렬화 순서와 무관하게 배치합니다.
        private static int CompareCells(DungeonCellRecord left, DungeonCellRecord right)
        {
            int y = left.coordinate.y.CompareTo(right.coordinate.y);
            return y != 0 ? y : left.coordinate.x.CompareTo(right.coordinate.x);
        }

        // 모든 gameplay spawn과 입·출구 주변 셀을 장식 점유 후보에서 제외합니다.
        private static HashSet<Vector2Int> CreateReservedCells(DungeonBlueprint blueprint, int radius)
        {
            var reserved = new HashSet<Vector2Int>();
            AddReservedArea(reserved, blueprint.entrance, radius + 1);
            AddReservedArea(reserved, blueprint.exit, radius + 1);
            for (int index = 0; index < blueprint.spawns.Count; index++)
            {
                DungeonSpawnRecord spawn = blueprint.spawns[index];
                if (spawn != null)
                    AddReservedArea(reserved, spawn.cell, radius);
            }
            return reserved;
        }

        // 한 기준 셀 주위의 Chebyshev 반경을 안전 구역 집합에 추가합니다.
        private static void AddReservedArea(ISet<Vector2Int> reserved, Vector2Int center, int radius)
        {
            for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                    reserved.Add(center + new Vector2Int(x, y));
        }

        // 현재 바닥 셀에서 Stage 외벽과 맞닿는 방향을 고정된 방위 순서로 수집합니다.
        private static List<int> FindBoundaryDirections(Vector2Int cell, ISet<Vector2Int> floor)
        {
            var result = new List<int>(2);
            for (int index = 0; index < Directions.Length; index++)
                if (!floor.Contains(cell + Directions[index]))
                    result.Add(index);
            return result;
        }

        // 각 외벽 후보에 프로필 밀도와 최대 개수를 적용해 벽 부착 자산을 배치합니다.
        private static void AddWallEntries(
            DungeonBlueprint blueprint,
            EchoVaultEnvironmentArtProfile profile,
            Vector2Int cell,
            IReadOnlyList<int> boundaryDirections,
            ICollection<EchoVaultDecorationPlanEntry> entries)
        {
            for (int index = 0; index < boundaryDirections.Count; index++)
            {
                if (entries.Count >= profile.MaximumDecorationCount)
                    return;
                int directionIndex = boundaryDirections[index];
                uint hash = HashCandidate(blueprint, profile, cell, directionIndex, 101);
                if (ToUnitFloat(hash) >= profile.WallPlacementChance)
                    continue;
                EchoVaultDecorationVariant variant = SelectVariant(
                    profile,
                    EchoVaultDecorationPlacement.Wall,
                    RotateHash(hash));
                if (variant != null)
                    entries.Add(CreateEntry(blueprint, profile, cell, directionIndex, variant, hash));
            }
        }

        // 방 가장자리 셀에는 통로 중앙을 비우고 얕은 콘솔·랙을 최대 하나만 배치합니다.
        private static void AddRoomEdgeEntry(
            DungeonBlueprint blueprint,
            EchoVaultEnvironmentArtProfile profile,
            Vector2Int cell,
            IReadOnlyList<int> boundaryDirections,
            ICollection<EchoVaultDecorationPlanEntry> entries)
        {
            if (boundaryDirections.Count == 0 || entries.Count >= profile.MaximumDecorationCount)
                return;
            uint hash = HashCandidate(blueprint, profile, cell, boundaryDirections.Count, 211);
            if (ToUnitFloat(hash) >= profile.RoomEdgePlacementChance)
                return;
            int directionIndex = boundaryDirections[(int)(RotateHash(hash) % (uint)boundaryDirections.Count)];
            EchoVaultDecorationVariant variant = SelectVariant(
                profile,
                EchoVaultDecorationPlacement.RoomEdge,
                RotateHash(RotateHash(hash)));
            if (variant != null)
                entries.Add(CreateEntry(blueprint, profile, cell, directionIndex, variant, hash));
        }

        // 네 방향이 모두 열린 방 내부 셀에 이동을 막지 않는 얇은 바닥 인셋을 배치합니다.
        private static void AddFloorInsetEntry(
            DungeonBlueprint blueprint,
            EchoVaultEnvironmentArtProfile profile,
            Vector2Int cell,
            ICollection<EchoVaultDecorationPlanEntry> entries)
        {
            if (entries.Count >= profile.MaximumDecorationCount)
                return;
            uint hash = HashCandidate(blueprint, profile, cell, 0, 307);
            if (ToUnitFloat(hash) >= profile.FloorInsetPlacementChance)
                return;
            EchoVaultDecorationVariant variant = SelectVariant(
                profile,
                EchoVaultDecorationPlacement.FloorInset,
                RotateHash(hash));
            if (variant != null)
                entries.Add(CreateEntry(blueprint, profile, cell, (int)(RotateHash(hash) % 4u), variant, hash));
        }

        // 배치 종류가 같은 Variant만 가중치로 선택해 프로필 목록 순서에서도 재현성을 유지합니다.
        private static EchoVaultDecorationVariant SelectVariant(
            EchoVaultEnvironmentArtProfile profile,
            EchoVaultDecorationPlacement placement,
            uint hash)
        {
            float totalWeight = 0f;
            for (int index = 0; index < profile.Variants.Count; index++)
            {
                EchoVaultDecorationVariant variant = profile.Variants[index];
                if (variant != null && variant.Placement == placement)
                    totalWeight += variant.Weight;
            }
            if (totalWeight <= 0f)
                return null;

            float pick = ToUnitFloat(hash) * totalWeight;
            EchoVaultDecorationVariant fallback = null;
            for (int index = 0; index < profile.Variants.Count; index++)
            {
                EchoVaultDecorationVariant variant = profile.Variants[index];
                if (variant == null || variant.Placement != placement)
                    continue;
                fallback = variant;
                pick -= variant.Weight;
                if (pick <= 0f)
                    return variant;
            }
            return fallback;
        }

        // 셀·벽 방향과 Variant에서 Stage 루트 기준 위치·회전·배율을 계산합니다.
        private static EchoVaultDecorationPlanEntry CreateEntry(
            DungeonBlueprint blueprint,
            EchoVaultEnvironmentArtProfile profile,
            Vector2Int cell,
            int directionIndex,
            EchoVaultDecorationVariant variant,
            uint hash)
        {
            float cellSize = blueprint.grid.cellSize;
            Vector3 center = CellToLocalPosition(blueprint.grid, cell);
            Vector2Int direction = Directions[Mathf.Clamp(directionIndex, 0, Directions.Length - 1)];
            Vector3 outward = new Vector3(direction.x, 0f, direction.y);
            Vector3 position;
            Quaternion rotation;
            switch (variant.Placement)
            {
                case EchoVaultDecorationPlacement.Wall:
                    position = center + outward * (cellSize * 0.5f - 0.08f);
                    rotation = Quaternion.LookRotation(-outward, Vector3.up);
                    break;
                case EchoVaultDecorationPlacement.RoomEdge:
                    position = center + outward * (cellSize * 0.5f - 0.42f);
                    rotation = Quaternion.LookRotation(-outward, Vector3.up);
                    break;
                default:
                    position = center + Vector3.up * 0.018f;
                    rotation = Quaternion.Euler(0f, directionIndex * 90f, 0f);
                    break;
            }

            Vector2 range = variant.UniformScaleRange;
            float scale = Mathf.Lerp(range.x, range.y, ToUnitFloat(RotateHash(hash)));
            string id = string.Format(
                "m8:v{0}:{1}:{2}:{3}:{4}:{5}",
                profile.ProfileVersion,
                variant.Placement,
                cell.x,
                cell.y,
                directionIndex,
                variant.VariantId);
            return new EchoVaultDecorationPlanEntry(
                id,
                variant,
                cell,
                variant.Placement,
                position,
                rotation,
                scale);
        }

        // Blueprint 그리드 셀을 Core MeshBuilder와 같은 Stage 로컬 좌표로 변환합니다.
        private static Vector3 CellToLocalPosition(DungeonGridRecord grid, Vector2Int cell)
        {
            return new Vector3(
                (cell.x - grid.width * 0.5f + 0.5f) * grid.cellSize,
                0f,
                (cell.y - grid.depth * 0.5f + 0.5f) * grid.cellSize);
        }

        // seed·최종 Blueprint hash·프로필 버전·후보 좌표를 플랫폼 독립 FNV-1a 값으로 섞습니다.
        private static uint HashCandidate(
            DungeonBlueprint blueprint,
            EchoVaultEnvironmentArtProfile profile,
            Vector2Int cell,
            int direction,
            int salt)
        {
            uint hash = FnvOffset;
            hash = Mix(hash, blueprint.seed);
            hash = Mix(hash, profile.ProfileVersion);
            hash = Mix(hash, cell.x);
            hash = Mix(hash, cell.y);
            hash = Mix(hash, direction);
            hash = Mix(hash, salt);
            string blueprintHash = blueprint.blueprintHash ?? string.Empty;
            for (int index = 0; index < blueprintHash.Length; index++)
                hash = (hash ^ blueprintHash[index]) * FnvPrime;
            return RotateHash(hash);
        }

        // 정수 한 값을 바이트 순서에 의존하지 않고 FNV-1a 상태에 추가합니다.
        private static uint Mix(uint hash, int value)
        {
            unchecked
            {
                hash = (hash ^ (byte)value) * FnvPrime;
                hash = (hash ^ (byte)(value >> 8)) * FnvPrime;
                hash = (hash ^ (byte)(value >> 16)) * FnvPrime;
                hash = (hash ^ (byte)(value >> 24)) * FnvPrime;
                return hash;
            }
        }

        // 인접한 해시 사용처 사이의 상관을 줄이는 고정 xorshift 혼합을 적용합니다.
        private static uint RotateHash(uint value)
        {
            unchecked
            {
                value ^= value << 13;
                value ^= value >> 17;
                value ^= value << 5;
                return value;
            }
        }

        // 부호 없는 24비트 해시를 0 이상 1 미만의 선택 값으로 변환합니다.
        private static float ToUnitFloat(uint value)
        {
            return (value & 0x00FFFFFFu) / 16777216f;
        }

        // 정렬된 장식 ID 목록을 짧은 16진 FNV 서명으로 축약해 재시작 회귀를 비교합니다.
        private static string ComputeSignature(IReadOnlyList<EchoVaultDecorationPlanEntry> entries)
        {
            uint hash = FnvOffset;
            for (int index = 0; index < entries.Count; index++)
            {
                string id = entries[index].DecorationId;
                for (int character = 0; character < id.Length; character++)
                    hash = (hash ^ id[character]) * FnvPrime;
                hash = (hash ^ (byte)'|') * FnvPrime;
            }
            return hash.ToString("x8");
        }
    }

    [DisallowMultipleComponent]
    public sealed class EchoVaultStageDecorator : MonoBehaviour
    {
        public const string DecorationRootName = "M8_EnvironmentDecoration";

        public EchoVaultDecorationReport LastReport { get; private set; }

        // Stage 표면 재질을 교체하고 결정적 Plan을 Collider 없는 시각 인스턴스로 구성합니다.
        public EchoVaultDecorationReport Decorate(
            DungeonStageInstance stage,
            EchoVaultEnvironmentArtProfile profile)
        {
            if (stage == null || stage.Root == null || stage.Blueprint == null)
                throw new ArgumentException("M8 decoration requires a complete Stage instance.", nameof(stage));
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));
            profile.ValidateOrThrow();

            ApplySurfaceMaterial(stage.Root, "Floor", profile.FloorMaterial);
            ApplySurfaceMaterial(stage.Root, "Walls", profile.WallMaterial);
            DisablePreviousDecoration(stage.Root.transform);

            EchoVaultDecorationPlan plan = EchoVaultDecorationPlanner.CreatePlan(stage.Blueprint, profile);
            var decorationRoot = new GameObject(DecorationRootName);
            decorationRoot.transform.SetParent(stage.Root.transform, false);
            var report = new EchoVaultDecorationReport { Signature = plan.Signature };
            for (int index = 0; index < plan.Entries.Count; index++)
            {
                EchoVaultDecorationPlanEntry entry = plan.Entries[index];
                GameObject instance = Instantiate(entry.Variant.Prefab, decorationRoot.transform, false);
                instance.name = entry.DecorationId;
                instance.transform.localPosition = entry.LocalPosition;
                instance.transform.localRotation = entry.LocalRotation;
                instance.transform.localScale = Vector3.one * entry.UniformScale;
                EchoVaultDecorationMarker marker = instance.AddComponent<EchoVaultDecorationMarker>();
                marker.Configure(entry.DecorationId, entry.Cell, entry.Placement);
                ConfigureRenderers(instance, report);
                report.DecorationCount++;
                if (entry.Placement == EchoVaultDecorationPlacement.Wall) report.WallCount++;
                else if (entry.Placement == EchoVaultDecorationPlacement.RoomEdge) report.RoomEdgeCount++;
                else report.FloorInsetCount++;
            }
            LastReport = report;
            return report;
        }

        // Floor 또는 Walls라는 Core 생성 Renderer에 M8 공유 URP 재질을 적용합니다.
        private static void ApplySurfaceMaterial(GameObject stageRoot, string objectName, Material material)
        {
            Renderer[] renderers = stageRoot.GetComponentsInChildren<Renderer>(true);
            for (int index = 0; index < renderers.Length; index++)
            {
                Renderer renderer = renderers[index];
                if (renderer != null && renderer.name == objectName)
                {
                    renderer.sharedMaterial = material;
                    return;
                }
            }
            throw new InvalidOperationException("M8 could not find Stage geometry renderer: " + objectName);
        }

        // 같은 Stage 인스턴스를 다시 꾸밀 때 이전 루트를 즉시 비활성화해 한 프레임 중복을 막습니다.
        private static void DisablePreviousDecoration(Transform stageRoot)
        {
            Transform previous = stageRoot.Find(DecorationRootName);
            if (previous == null)
                return;
            previous.name = DecorationRootName + "_PendingDestroy";
            previous.gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(previous.gameObject);
            else
                DestroyImmediate(previous.gameObject);
        }

        // 장식 Renderer를 공유 재질·Probe 기반으로 유지하고 런타임 Renderer 예산을 집계합니다.
        private static void ConfigureRenderers(GameObject instance, EchoVaultDecorationReport report)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int index = 0; index < renderers.Length; index++)
            {
                Renderer renderer = renderers[index];
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.BlendProbes;
                report.RendererCount++;
            }
        }
    }
}
