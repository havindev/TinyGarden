using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TinyGarden
{
    internal sealed class GardenDrag : MonoBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Action<PointerEventData> Begin;
        internal Action<PointerEventData> Move;
        internal Action<PointerEventData> End;
        internal ScrollRect List;
        bool scrolling;
        int? activePointer;

        public void OnInitializePotentialDrag(PointerEventData eventData) =>
            List?.OnInitializePotentialDrag(eventData);

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (activePointer.HasValue)
                return;
            activePointer = eventData.pointerId;
            Vector2 direction = eventData.position - eventData.pressPosition;
            scrolling = List != null && (Begin == null || Mathf.Abs(direction.x) >= Mathf.Abs(direction.y));
            if (scrolling)
                List.OnBeginDrag(eventData);
            else
                Begin?.Invoke(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (activePointer != eventData.pointerId)
                return;
            if (scrolling)
                List.OnDrag(eventData);
            else
                Move?.Invoke(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (activePointer != eventData.pointerId)
                return;
            activePointer = null;
            if (scrolling)
                List.OnEndDrag(eventData);
            else
                End?.Invoke(eventData);
        }
    }

    internal sealed class GardenWorldTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerClickHandler, IDragHandler
    {
        const float HoldSeconds = .45f;
        internal Action<Vector2> Tap;
        internal Action<Vector2> Hold;
        internal Action<Vector2> Move;
        internal Action<Vector2> Release;
        int? pointer;
        Vector2 start;
        float pressedAt;
        bool movedEarly;
        bool held;
        int? releasedTap;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointer.HasValue || eventData.button != PointerEventData.InputButton.Left)
                return;
            pointer = eventData.pointerId;
            start = eventData.position;
            pressedAt = Time.unscaledTime;
            movedEarly = held = false;
            releasedTap = null;
        }

        void Update()
        {
            if (!pointer.HasValue || movedEarly || held || Time.unscaledTime - pressedAt < HoldSeconds)
                return;
            held = true;
            Hold?.Invoke(start);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (pointer != eventData.pointerId)
                return;
            if (held)
                Move?.Invoke(eventData.position);
            else if ((eventData.position - start).magnitude > Mathf.Max(12, Screen.width * .018f))
                movedEarly = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pointer != eventData.pointerId)
                return;
            pointer = null;
            if (held)
                Release?.Invoke(eventData.position);
            else if (!movedEarly && !eventData.dragging &&
                (eventData.position - start).magnitude <= Mathf.Max(12, Screen.width * .018f) &&
                Time.unscaledTime - pressedAt < HoldSeconds)
                releasedTap = eventData.pointerId;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (releasedTap != eventData.pointerId)
                return;
            releasedTap = null;
            Tap?.Invoke(eventData.position);
        }

        internal void Cancel()
        {
            pointer = null;
            releasedTap = null;
        }

        void OnDisable() => Cancel();
        void OnApplicationPause(bool paused)
        {
            if (paused)
                Cancel();
        }
    }
}
