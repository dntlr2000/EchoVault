using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace CodexRemix1.Game
{
    [DisallowMultipleComponent]
    public sealed class NoraUiInputBridge : MonoBehaviour
    {
        private readonly List<InputActionReference> ownedReferences = new List<InputActionReference>();
        private GameObject ownedEventSystem;

        // 기존 프로젝트 포인터 Action만 연결해 방향키 탐색과 채팅 편집의 입력 경로를 분리합니다.
        private void Awake()
        {
            // 다른 화면이 소유한 EventSystem이나 탐색 정책은 변경하지 않습니다.
            if (FindAnyObjectByType<EventSystem>() != null)
                return;
            InputActionAsset actions = InputSystem.actions;
            if (actions == null)
            {
                Debug.LogError("NORA requires the existing project-wide Input Actions.", this);
                return;
            }
            ownedEventSystem = new GameObject("NORA Pointer Event System");
            ownedEventSystem.SetActive(false);
            ownedEventSystem.transform.SetParent(transform, false);
            EventSystem eventSystem = ownedEventSystem.AddComponent<EventSystem>();
            eventSystem.sendNavigationEvents = false;
            InputSystemUIInputModule module = ownedEventSystem.AddComponent<InputSystemUIInputModule>();
            module.actionsAsset = actions;
            module.point = CreateReference(actions, "UI/Point");
            module.leftClick = CreateReference(actions, "UI/Click");
            module.rightClick = CreateReference(actions, "UI/RightClick");
            module.scrollWheel = CreateReference(actions, "UI/ScrollWheel");
            module.move = null;
            module.submit = null;
            module.cancel = null;
            module.deselectOnBackgroundClick = true;
            ownedEventSystem.SetActive(true);
        }

        // 프로젝트 Action 자산을 복제·변경하지 않고 이 브리지에 필요한 런타임 참조만 만듭니다.
        private InputActionReference CreateReference(InputActionAsset actions, string actionPath)
        {
            InputActionReference reference = InputActionReference.Create(actions.FindAction(actionPath, true));
            ownedReferences.Add(reference);
            return reference;
        }

        // NORA 제거와 Scene 재시작 때 직접 만든 EventSystem과 참조만 정리합니다.
        private void OnDestroy()
        {
            if (ownedEventSystem != null)
            {
                ownedEventSystem.SetActive(false);
                Destroy(ownedEventSystem);
            }
            foreach (InputActionReference reference in ownedReferences)
                if (reference != null)
                    Destroy(reference);
            ownedReferences.Clear();
        }
    }
}
