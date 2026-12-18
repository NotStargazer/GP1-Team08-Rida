using System.Runtime.CompilerServices;
using UI;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements.Experimental;

public class PointTrackerVisual : MonoBehaviour
{
    [SerializeField] private int maxPoints;
    [SerializeField] private int tugOfWar;
    [SerializeField] private Transform pointer;
    [SerializeField] private MeshRenderer ropeRenderer;

    [SerializeField] float length;
    [SerializeField] float edge;

    MaterialPropertyBlock propertyBlock;

    private Transition transition;

    Vector3 pointerStartPosition;
    Vector3 pointerEndPosition;

    float ropeStartPosition;
    float ropeEndPosition;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();
    }
    
    private void Update()
    {
        transition.Update();
    }

    public void SetTracker(int maxPointSet)
    {
        maxPoints = maxPointSet - 1;
        if (maxPoints <= 0)
        {
            maxPoints = 1;
        }
        length = ropeRenderer.gameObject.transform.localScale.x;

        edge = (length / 2) / maxPoints;

        pointer.localPosition = new Vector3(0, 0, -0.1f);

        PointTrackVisual(0);
    }

    public void PointTrackVisual (int points)
    {
        pointerStartPosition = pointer.position;
        ropeStartPosition = (length / 2 - (tugOfWar * edge)) / 10f;

        tugOfWar = points;

        int maxim = Mathf.Abs(tugOfWar);
        float parity = Mathf.Sign(tugOfWar);

        maxim = Mathf.Min(maxim, maxPoints);
        tugOfWar = maxim * (int)parity;

        pointerEndPosition = new Vector3(tugOfWar * edge, 0, -0.1f);

        ropeEndPosition = (length / 2 - (tugOfWar * edge)) / 10f;

        transition = new Transition(Tick);

        transition.StartTransition(1f, 0f, 1f, easeFunc: Easing.OutBack);
    }

    private void Tick(float time)
    {
        float xPosition = Mathf.Lerp(pointerStartPosition.x, pointerEndPosition.x, time);
        pointer.localPosition = new Vector3(xPosition, 0, -0.1f);

        float ropePosition = Mathf.Lerp(ropeStartPosition, ropeEndPosition, time);
        propertyBlock.SetVector("_BaseMap_ST", new Vector4(1, 1, ropePosition));
        ropeRenderer.SetPropertyBlock(propertyBlock);
    }
}
