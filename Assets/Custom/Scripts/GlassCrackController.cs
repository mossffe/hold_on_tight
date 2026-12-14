using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using Unity.VisualScripting;

public class GlassCrackController : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] List<Transform> shatter;
    [SerializeField] List<Transform> explode;

    [SerializeField] AudioClip glassCrackSFX;
    [SerializeField] AudioClip glassShaterSFX;

    [SerializeField] GameObject shatteredPrefab;

    void Start()
    {
    }

    void Update()
    {
        foreach(Transform obj in shatter)
        {
            if(Vector3.Distance(obj.position, player.position) < 12.0f)
            {
                Shatter(obj);
                break;
            }
        }

        foreach (Transform obj in explode)
        {
            if (Vector3.Distance(obj.position, player.position) < 12.0f)
            {
                Explode(obj);
                break;
            }
        }
    }

    void Shatter(Transform obj)
    {
        var newObj = Instantiate(shatteredPrefab, obj.position, obj.rotation, obj.parent);
        shatter.Remove(obj);
        Destroy(obj.gameObject);

        newObj.GetComponent<AudioSource>().PlayOneShot(glassCrackSFX);
    }

    void Explode(Transform obj)
    {
        var newObj = Instantiate(shatteredPrefab, obj.position, obj.rotation, obj.parent);
        explode.Remove(obj);
        Destroy(obj.gameObject);

        foreach(Transform child in newObj.GetNamedChild("fractures").transform)
        {
            Rigidbody rb = child.AddComponent<Rigidbody>();
            rb.AddForceAtPosition(
                2 * new Vector3(Random.Range(0f, 1f), -1, Random.Range(0f, 1f)),
                child.transform.position,
                ForceMode.Impulse
            );
        }

        newObj.GetComponent<AudioSource>().PlayOneShot(glassShaterSFX);
    }
}
