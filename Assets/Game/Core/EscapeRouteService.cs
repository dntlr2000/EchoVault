using System;
using System.Collections.Generic;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    public sealed class EscapeRouteService
    {
        private static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        private readonly HashSet<Vector2Int> floor = new HashSet<Vector2Int>();
        private readonly Dictionary<Vector2Int, Vector2Int> previous = new Dictionary<Vector2Int, Vector2Int>();
        private readonly Queue<Vector2Int> queue = new Queue<Vector2Int>();
        private readonly DungeonGridRecord grid;
        private readonly Dictionary<string, Vector2Int> gateCells = new Dictionary<string, Vector2Int>(StringComparer.Ordinal);
        public Vector2Int CoreCell { get; private set; }
        public Vector2Int ExtractionCell { get; private set; }
        public IReadOnlyDictionary<string, Vector2Int> GateCells => gateCells;
        public float BaselineDistanceMeters { get; private set; }
        public float CellSize => grid.cellSize;

        // 최종 Blueprint의 바닥과 미션 위치를 읽고 비상문 없는 필수 복귀 경로를 검증합니다.
        public EscapeRouteService(DungeonBlueprint blueprint)
        {
            if (blueprint == null || blueprint.grid == null || blueprint.grid.cellSize <= 0f)
                throw new ArgumentException("M9 requires a valid final Blueprint.");
            grid = blueprint.grid;
            foreach (DungeonCellRecord record in blueprint.cells)
                if (record != null && (record.flags & DungeonCellFlags.Floor) != 0) floor.Add(record.coordinate);
            int cores = 0, extractions = 0;
            foreach (DungeonSpawnRecord spawn in blueprint.spawns)
            {
                if (spawn == null) continue;
                if (spawn.contentKey == EchoVaultStageContract.VaultCoreKey) { CoreCell = spawn.cell; cores++; }
                if (spawn.contentKey == EchoVaultStageContract.ExtractionKey) { ExtractionCell = spawn.cell; extractions++; }
                if (spawn.contentKey == EchoVaultStageContract.EmergencyGateKey) gateCells.Add(spawn.spawnId, spawn.cell);
            }
            var baseline = new List<Vector2Int>();
            if (cores != 1 || extractions != 1 || !TryFindPath(CoreCell, new HashSet<Vector2Int>(gateCells.Values), baseline))
                throw new InvalidOperationException("M9: no mandatory core-to-extraction route with emergency gates closed.");
            BaselineDistanceMeters = (baseline.Count - 1) * grid.cellSize;
        }

        // 4방향 BFS의 고정 방문 순서로 벽과 차단된 셀을 피해 최단 경로를 복원합니다.
        public bool TryFindPath(Vector2Int start, ISet<Vector2Int> blocked, List<Vector2Int> destination)
        {
            destination.Clear();
            previous.Clear();
            queue.Clear();
            if (!floor.Contains(start) || !floor.Contains(ExtractionCell) ||
                (blocked != null && (blocked.Contains(start) || blocked.Contains(ExtractionCell)))) return false;
            previous.Add(start, start);
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                if (current == ExtractionCell)
                {
                    for (Vector2Int cell = current; ; cell = previous[cell])
                    {
                        destination.Add(cell);
                        if (cell == start) break;
                    }
                    destination.Reverse();
                    return true;
                }
                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = current + direction;
                    if (!floor.Contains(next) || previous.ContainsKey(next) || (blocked != null && blocked.Contains(next))) continue;
                    previous.Add(next, current);
                    queue.Enqueue(next);
                }
            }
            return false;
        }

        // 생성 메시와 동일한 중심 기준 로컬 좌표를 반환합니다.
        public Vector3 CellToLocal(Vector2Int cell)
        {
            return new Vector3((cell.x - (grid.width - 1) * 0.5f) * grid.cellSize, 0f,
                (cell.y - (grid.depth - 1) * 0.5f) * grid.cellSize);
        }

        // 실제 플레이어 위치가 놓인 셀만 선택하며 벽 너머 가까운 셀로 순간 연결하지 않습니다.
        public bool TryLocalToCell(Vector3 local, out Vector2Int cell)
        {
            cell = new Vector2Int(Mathf.RoundToInt(local.x / grid.cellSize + (grid.width - 1) * 0.5f),
                Mathf.RoundToInt(local.z / grid.cellSize + (grid.depth - 1) * 0.5f));
            return floor.Contains(cell);
        }
    }
}
