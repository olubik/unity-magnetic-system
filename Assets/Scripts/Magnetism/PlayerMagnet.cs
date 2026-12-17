using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerMagnet : MonoBehaviour
{
    private PlayerInputReader playerInput;
    private PlayerPolarityVisual playerPolarityVisual;
    private MagneticPolarity? activePolarity;

    [SerializeField]
    private int maxHits = 30;
    private RaycastHit[] hits;
    private HashSet<MagneticObject> currentTargets = new HashSet<MagneticObject>();
    private HashSet<MagneticObject> previousTargets = new HashSet<MagneticObject>();

    [SerializeField]
    private Camera cam;

    [SerializeField]
    private float magnetRadius = 2f;
    [SerializeField]
    private float magnetDistance = 30f;
    [SerializeField]
    private float maxMagneticForce = 40f;
    [SerializeField]
    private float minMagneticForce = 2f;
    [SerializeField]
    private LayerMask magneticLayer;


    void Awake()
    {
        playerInput = GetComponent<PlayerInputReader>();
        playerPolarityVisual = GetComponentInChildren<PlayerPolarityVisual>();
        hits = new RaycastHit[maxHits];
    }

    void Update()
    {
        UpdateActivePolarity();
    }

    void FixedUpdate()
    {
        previousTargets.Clear();
        previousTargets.AddRange(currentTargets);
        currentTargets.Clear();

        if (activePolarity != null)
        {
            DetectMagneticObjects();
        }

        UpdateTargetOutlines();
    }

    private void UpdateActivePolarity()
    {
        if (playerInput.IsLeftMouseButtonHeld == playerInput.IsRightMouseButtonHeld)
        {
            activePolarity = null;
            playerPolarityVisual.SetPolarity(activePolarity);
            return;
        }

        activePolarity = playerInput.IsLeftMouseButtonHeld ? MagneticPolarity.Positive : MagneticPolarity.Negative;
        playerPolarityVisual.SetPolarity(activePolarity);
    }

    private void DetectMagneticObjects()
    {
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        Vector3 origin = transform.position + Vector3.up;
        Vector3 aimPoint = ray.GetPoint(magnetDistance);
        Vector3 direction = (aimPoint - origin).normalized;

        int count = Physics.SphereCastNonAlloc(origin, magnetRadius, direction, hits, magnetDistance, magneticLayer);

        if (count == maxHits) Debug.LogWarning("Magnet hit buffer full. Consider increasing maxHits.");

        for (int i = 0; i < count; i++)
        {
            if (!hits[i].collider.TryGetComponent(out MagneticObject newTarget)) continue;
            if (currentTargets.Contains(newTarget)) continue;
            currentTargets.Add(newTarget);

            Rigidbody rb = newTarget.GetComponent<Rigidbody>();
            if (rb == null) continue;

            Vector3 forceDir = (transform.position - rb.position).normalized;

            if (activePolarity == newTarget.Polarity)
            {
                forceDir = -forceDir;
            }

            float distance = Vector3.Distance(transform.position, rb.position);
            float distanceFactor = Mathf.Clamp01(distance / magnetDistance);

            float force = Mathf.Lerp(maxMagneticForce, minMagneticForce, distanceFactor);
            rb.AddForce(forceDir * force, ForceMode.Force);
        }
    }

    private void UpdateTargetOutlines()
    {
        foreach (MagneticObject target in previousTargets)
        {
            if (!currentTargets.Contains(target)) target.SetOutline(false);
        }
        foreach (MagneticObject target in currentTargets)
        {
            if (!previousTargets.Contains(target)) target.SetOutline(true);
        }
    }
}
