using UnityEngine;

public class ItemBase : MonoBehaviour
{
    [SerializeField] protected float radius;

    public ItemType Type { get; protected set; }
    public float Radius => radius;
    public int ID { get; set; }
}