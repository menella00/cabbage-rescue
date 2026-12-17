using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Настройки взаимодействия")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    public bool CanInteract { get; set; } = false;

    private readonly List<MonoBehaviour> nearbyObjects = new List<MonoBehaviour>();
    private string lastPrompt = string.Empty;

    public event Action<string> OnPromptChanged;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();
    }

    private void Update()
    {
        if (!CanInteract)
        {
            UpdatePrompt(string.Empty);
            return;
        }

        IInteractable closest = GetClosestInteractable();
        UpdatePrompt(closest != null ? closest.GetInteractionPrompt() : string.Empty);

        if (closest != null && Input.GetKeyDown(interactKey))
        {
            closest.Interact(inventory);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null) return;

        IInteractable interactable = other.GetComponentInParent<IInteractable>();
        if (interactable is MonoBehaviour mb && !nearbyObjects.Contains(mb))
        {
            nearbyObjects.Add(mb);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other == null) return;

        IInteractable interactable = other.GetComponentInParent<IInteractable>();
        if (interactable is MonoBehaviour mb)
        {
            nearbyObjects.Remove(mb);
        }
    }

    private IInteractable GetClosestInteractable()
    {
        IInteractable best = null;
        float bestSqrDist = float.MaxValue;

        for (int i = nearbyObjects.Count - 1; i >= 0; i--)
        {
            MonoBehaviour mb = nearbyObjects[i];
            if (mb == null)
            {
                nearbyObjects.RemoveAt(i);
                continue;
            }

            if (mb is IInteractable interactable && interactable.CanInteract())
            {
                float sqrDist = (mb.transform.position - transform.position).sqrMagnitude;
                if (sqrDist < bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    best = interactable;
                }
            }
        }

        return best;
    }

    private void UpdatePrompt(string prompt)
    {
        if (prompt == lastPrompt) return;
        lastPrompt = prompt;
        OnPromptChanged?.Invoke(prompt);
    }
}