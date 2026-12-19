using System.Collections.Generic;
using TheLastCall.Player;
using UnityEngine;

namespace TheLastCall.Interaction
{
    public class HidingSpot : MonoBehaviour, IInteractable
    {
        public static IReadOnlyList<HidingSpot> AllSpots => _allSpots;
        private static readonly List<HidingSpot> _allSpots = new List<HidingSpot>();

        [Header("Hiding Spot")]
        [SerializeField] private string displayName = "Cupboard";
        [SerializeField] private Transform hidePoint;
        [SerializeField] private Transform exitPoint;

        public string DisplayName => displayName;
        public Transform HidePoint => hidePoint != null ? hidePoint : transform;
        public Transform ExitPoint => exitPoint != null ? exitPoint : transform;
        public bool IsOccupied { get; private set; }
        public bool CanInteract => !IsOccupied;

        private void OnEnable()
        {
            if (!_allSpots.Contains(this))
            {
                _allSpots.Add(this);
            }
        }

        private void OnDisable()
        {
            _allSpots.Remove(this);
        }

        public string GetPrompt()
        {
            return "Hide";
        }

        public void Interact(InteractionController interactor)
        {
            if (IsOccupied || interactor == null)
            {
                return;
            }

            HidingController hidingController = interactor.GetComponentInParent<HidingController>();
            if (hidingController == null)
            {
                Debug.LogError($"{nameof(HidingSpot)} on '{name}' could not find a {nameof(HidingController)} on the interactor.", this);
                return;
            }

            hidingController.Enter(this);
        }

        public void SetOccupied(bool occupied)
        {
            IsOccupied = occupied;
        }
    }
}
