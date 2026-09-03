using System;
using System.Collections.Generic;
using System.Text;

namespace CodexRemix1.Game
{
    public sealed class DungeonContentBindingReport
    {
        private readonly Dictionary<string, int> boundCounts =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<string> errors = new List<string>();

        public IReadOnlyDictionary<string, int> BoundCounts { get { return boundCounts; } }
        public IReadOnlyList<string> Errors { get { return errors; } }
        public int BoundObjectCount { get; private set; }
        public bool IsValid { get { return errors.Count == 0; } }

        // 새 바인딩 결과를 빈 수량과 오류 목록으로 시작합니다.
        public DungeonContentBindingReport()
        {
        }

        // 성공적으로 연결한 Content Key 수량을 하나 증가시킵니다.
        public void RecordBound(string contentKey)
        {
            int count;
            boundCounts.TryGetValue(contentKey ?? string.Empty, out count);
            boundCounts[contentKey ?? string.Empty] = count + 1;
            BoundObjectCount++;
        }

        // 검증 실패 사유를 중복 없이 결과에 추가합니다.
        public void AddError(string message)
        {
            if (string.IsNullOrWhiteSpace(message) || errors.Contains(message))
                return;
            errors.Add(message.Trim());
        }

        // 지정 Content Key에 실제 연결된 수량을 반환합니다.
        public int CountFor(string contentKey)
        {
            int count;
            return boundCounts.TryGetValue(contentKey ?? string.Empty, out count) ? count : 0;
        }

        // 바인딩 수량과 오류를 로그에 적합한 한 줄 요약으로 변환합니다.
        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("bound=").Append(BoundObjectCount)
                .Append(" errors=").Append(errors.Count);
            for (int i = 0; i < errors.Count; i++)
                builder.Append(" | ").Append(errors[i]);
            return builder.ToString();
        }
    }
}
