using System;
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
        const double SampleWindow = .075;
        const double MinimumSampleDuration = .012;
        // The approved preview measures this speed in CSS pixels per millisecond at a 54px row pitch.
        const float MomentumThreshold = .22f * 1000f * RowPitch / 54f;
        const float MomentumProjectionTime = .108f;
        const float MaxMomentumDistance = RowPitch * 1.55f;
        const int MaxMomentumRows = 2;
        const float MomentumDuration = .188f;

        bool pointerDown;
        bool dragging;
        float pointerOriginY;
        float pointerOriginOffset;
        double pointerSampleTime;
        float pointerSampleOffset;
        float pointerVelocity;
        bool snapPending;
        float snapDelay;
        bool momentumActive;
        float momentumStart;
        float momentumTarget;
        float momentumElapsed;

        internal float Offset { get; private set; } = MaxOffset;
        internal int SelectedTier => TierAt(0f);

        internal void Select(int tier)
        {
            Offset = OffsetFor(Mathf.Clamp(tier, 1, FormationDifficulty.MaxLevel));
            pointerDown = false;
            dragging = false;
            CancelMomentum();
        }

        internal int TierAt(float centerRelativeY)
        {
            int row = RowAt(Offset + centerRelativeY);
            int tier = FormationDifficulty.MaxLevel - row;
            return tier >= 1 && tier <= FormationDifficulty.MaxLevel ? tier : 0;
        }

        internal void BeginPointer(float y, double time)
        {
            CancelMomentum();
            pointerDown = true;
            dragging = false;
            pointerOriginY = y;
            pointerOriginOffset = Offset;
            pointerSampleTime = time;
            pointerSampleOffset = Offset;
            pointerVelocity = 0f;
        }

        internal void MovePointer(float y, double time)
        {
            if (!pointerDown) return;

            float movement = y - pointerOriginY;
            dragging |= Mathf.Abs(movement) > DragThreshold;
            if (!dragging) return;

            Offset = Mathf.Clamp(pointerOriginOffset - movement, 0f, MaxOffset);
            double elapsed = time - pointerSampleTime;
            if (elapsed <= 0d) return;

            float velocity = (Offset - pointerSampleOffset) / (float)Math.Max(MinimumSampleDuration, elapsed);
            pointerVelocity = elapsed < SampleWindow ? .35f * pointerVelocity + .65f * velocity : velocity;
            pointerSampleTime = time;
            pointerSampleOffset = Offset;
        }

        internal bool EndPointer(double time, bool allowMomentum)
        {
            bool wasDrag = dragging;
            if (pointerDown)
            {
                float velocity = wasDrag && allowMomentum && time - pointerSampleTime < SampleWindow ? pointerVelocity : 0f;
                SettlePointer(velocity);
            }

            pointerDown = false;
            dragging = false;
            return wasDrag;
        }

        internal void ScrollWheel(float delta)
        {
            if (pointerDown || delta == 0f) return;

            CancelMomentum();
            Offset = Mathf.Clamp(Offset + delta / WheelDeltaPerRow * RowPitch, 0f, MaxOffset);
            snapPending = true;
            snapDelay = WheelSettleDelay;
        }

        internal void CancelMomentum()
        {
            momentumActive = false;
            snapPending = false;
        }

        internal void Tick(float deltaTime)
        {
            if (pointerDown || deltaTime <= 0f) return;

            if (momentumActive)
            {
                momentumElapsed = Mathf.Min(momentumElapsed + deltaTime, MomentumDuration);
                float remaining = 1f - momentumElapsed / MomentumDuration;
                Offset = Mathf.Lerp(momentumStart, momentumTarget, 1f - remaining * remaining * remaining);
                momentumActive = momentumElapsed < MomentumDuration;
                return;
            }

            if (!snapPending) return;

            float timeAfterDelay = deltaTime - snapDelay;
            snapDelay = Mathf.Max(0f, snapDelay - deltaTime);
            if (timeAfterDelay <= 0f) return;

            float targetOffset = OffsetFor(SelectedTier);
            Offset = Mathf.MoveTowards(Offset, targetOffset, timeAfterDelay * SettleSpeed);
            snapPending = Offset != targetOffset;
        }

        void SettlePointer(float velocity)
        {
            snapDelay = 0f;
            snapPending = true;
            if (Mathf.Abs(velocity) < MomentumThreshold) return;

            int nearestRow = RowAt(Offset);
            float carry = Mathf.Clamp(velocity * MomentumProjectionTime, -MaxMomentumDistance, MaxMomentumDistance);
            int targetRow = Mathf.Clamp(RowAt(Offset + carry),
                Mathf.Max(0, nearestRow - MaxMomentumRows),
                Mathf.Min(FormationDifficulty.MaxLevel - 1, nearestRow + MaxMomentumRows));
            if (targetRow == nearestRow) return;

            snapPending = false;
            momentumActive = true;
            momentumStart = Offset;
            momentumTarget = targetRow * RowPitch;
            momentumElapsed = 0f;
        }

        static int RowAt(float offset) => Mathf.FloorToInt(offset / RowPitch + .5f);
        static float OffsetFor(int tier) => (FormationDifficulty.MaxLevel - tier) * RowPitch;
    }
}
