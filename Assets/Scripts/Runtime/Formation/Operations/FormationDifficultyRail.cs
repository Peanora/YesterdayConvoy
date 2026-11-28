using UnityEngine;

namespace YesterdayConvoy
{
    internal sealed class FormationDifficultyRail
    {
        internal const float RowPitch = 62f;
        internal const int VisibleRows = 5;

        const float MaxOffset = (FormationDifficulty.MaxLevel - 1) * RowPitch;
        const float DragThreshold = 5f;
        const float WheelDeltaPerRow = 3f;
        const float WheelSettleDelay = .09f;
        const float SettleSpeed = RowPitch * 6f;

        bool pointerDown;
        bool dragging;
        float pointerOriginY;
        float pointerOriginOffset;
        bool snapPending;
        float snapDelay;

        internal float Offset { get; private set; } = MaxOffset;
        internal int SelectedTier => TierAt(0f);

        internal void Select(int tier)
        {
            Offset = OffsetFor(Mathf.Clamp(tier, 1, FormationDifficulty.MaxLevel));
            pointerDown = false;
            dragging = false;
            snapPending = false;
        }

        internal int TierAt(float centerRelativeY)
        {
            int row = Mathf.FloorToInt((Offset + centerRelativeY) / RowPitch + .5f);
            int tier = FormationDifficulty.MaxLevel - row;
            return tier >= 1 && tier <= FormationDifficulty.MaxLevel ? tier : 0;
        }

        internal void BeginPointer(float y)
        {
            pointerDown = true;
            dragging = false;
            pointerOriginY = y;
            pointerOriginOffset = Offset;
        }

        internal void MovePointer(float y)
        {
            if (!pointerDown) return;

            float movement = y - pointerOriginY;
            dragging |= Mathf.Abs(movement) > DragThreshold;
            if (dragging)
                Offset = Mathf.Clamp(pointerOriginOffset - movement, 0f, MaxOffset);
        }

        internal bool EndPointer()
        {
            bool wasDrag = dragging;
            if (pointerDown)
            {
                snapPending = true;
                snapDelay = 0f;
            }

            pointerDown = false;
            dragging = false;
            return wasDrag;
        }

        internal void ScrollWheel(float delta)
        {
            if (pointerDown || delta == 0f) return;

            Offset = Mathf.Clamp(Offset + delta / WheelDeltaPerRow * RowPitch, 0f, MaxOffset);
            snapPending = true;
            snapDelay = WheelSettleDelay;
        }

        internal void Tick(float deltaTime)
        {
            if (pointerDown || !snapPending || deltaTime <= 0f) return;

            float timeAfterDelay = deltaTime - snapDelay;
            snapDelay = Mathf.Max(0f, snapDelay - deltaTime);
            if (timeAfterDelay <= 0f) return;

            float targetOffset = OffsetFor(SelectedTier);
            Offset = Mathf.MoveTowards(Offset, targetOffset, timeAfterDelay * SettleSpeed);
            snapPending = Offset != targetOffset;
        }

        static float OffsetFor(int tier) => (FormationDifficulty.MaxLevel - tier) * RowPitch;
    }
}
