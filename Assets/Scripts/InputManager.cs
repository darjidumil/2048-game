using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Puzzle2048
{
    /// <summary>
    /// Captures keyboard (Arrow keys & WASD) and swipe (touch & mouse drag) inputs
    /// and translates them into directional move events.
    /// </summary>
    public sealed class InputManager : MonoBehaviour
    {
        [Header("Swipe Settings")]
        [Tooltip("Minimum drag distance in pixels before a swipe is recognized.")]
        [SerializeField] private float minSwipeDistancePixels = 45f;

        private Vector2 _pointerStartPos;
        private bool _isTrackingPointer;
        private int _activeTouchId = -1;
        private readonly List<RaycastResult> _raycastBuffer = new List<RaycastResult>(8);

        public event Action<MoveDirection> OnMoveInput;
        public event Action OnUndoInput;

        public bool InputEnabled { get; set; } = true;

        private void Update()
        {
            if (!InputEnabled)
            {
                _isTrackingPointer = false;
                _activeTouchId = -1;
                return;
            }

            HandleKeyboardInput();
            HandleTouchSwipeInput();
            HandleMouseSwipeFallback();
        }

        private void HandleKeyboardInput()
        {
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                OnMoveInput?.Invoke(MoveDirection.Up);
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                OnMoveInput?.Invoke(MoveDirection.Down);
            }
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                OnMoveInput?.Invoke(MoveDirection.Left);
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                OnMoveInput?.Invoke(MoveDirection.Right);
            }
            else if (Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.U))
            {
                OnUndoInput?.Invoke();
            }
        }

        private void HandleTouchSwipeInput()
        {
            if (Input.touchCount == 0)
            {
                return;
            }

            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    if (!IsPointerOverInteractiveUI(touch.position))
                    {
                        _activeTouchId = touch.fingerId;
                        _pointerStartPos = touch.position;
                        _isTrackingPointer = true;
                    }
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    if (_isTrackingPointer && touch.fingerId == _activeTouchId)
                    {
                        EvaluateSwipe(_pointerStartPos, touch.position);
                        _isTrackingPointer = false;
                        _activeTouchId = -1;
                    }
                    break;
            }
        }

        private void HandleMouseSwipeFallback()
        {
            // Skip mouse emulation while touch input is active to avoid double-triggering.
            if (Input.touchCount > 0)
            {
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                Vector2 pos = Input.mousePosition;
                if (!IsPointerOverInteractiveUI(pos))
                {
                    _pointerStartPos = pos;
                    _isTrackingPointer = true;
                }
            }
            else if (Input.GetMouseButtonUp(0) && _isTrackingPointer)
            {
                EvaluateSwipe(_pointerStartPos, Input.mousePosition);
                _isTrackingPointer = false;
            }
        }

        private void EvaluateSwipe(Vector2 startPos, Vector2 endPos)
        {
            Vector2 delta = endPos - startPos;
            float threshold = GetScaledSwipeThreshold();

            if (delta.magnitude < threshold)
            {
                return;
            }

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                OnMoveInput?.Invoke(delta.x > 0f ? MoveDirection.Right : MoveDirection.Left);
            }
            else
            {
                OnMoveInput?.Invoke(delta.y > 0f ? MoveDirection.Up : MoveDirection.Down);
            }
        }

        private float GetScaledSwipeThreshold()
        {
            if (Screen.dpi > 0f)
            {
                return Mathf.Clamp(Screen.dpi * 0.25f, 32f, 110f);
            }

            return minSwipeDistancePixels;
        }

        private bool IsPointerOverInteractiveUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            var pointerData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

            _raycastBuffer.Clear();
            EventSystem.current.RaycastAll(pointerData, _raycastBuffer);

            for (int i = 0; i < _raycastBuffer.Count; i++)
            {
                GameObject hit = _raycastBuffer[i].gameObject;
                if (hit.GetComponentInParent<Selectable>() != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
