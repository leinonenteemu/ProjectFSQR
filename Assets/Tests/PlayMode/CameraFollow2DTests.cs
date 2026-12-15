using NUnit.Framework;
using UnityEngine;

public sealed class CameraFollow2DTests
{
    private GameObject cameraObject;
    private GameObject targetObject;
    private CameraFollow2D cameraFollow;

    [SetUp]
    public void SetUp()
    {
        cameraObject = new GameObject("Test Following Camera");
        cameraObject.SetActive(false);
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        cameraFollow = cameraObject.AddComponent<CameraFollow2D>();

        targetObject = new GameObject("Test Camera Target");
        cameraFollow.SetTarget(targetObject.transform);
        cameraObject.SetActive(true);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(cameraObject);
        Object.DestroyImmediate(targetObject);
    }

    [Test]
    public void CameraStaysInDeadZoneAndOnlyFollowsUpward()
    {
        cameraFollow.Follow(1f);
        Assert.That(cameraObject.transform.position.y, Is.EqualTo(0f));

        targetObject.transform.position = new Vector3(0f, 4f, 0f);
        cameraFollow.Follow(1f);
        float followedY = cameraObject.transform.position.y;

        Assert.That(followedY, Is.GreaterThan(0f));
        Assert.That(cameraObject.transform.position.x, Is.EqualTo(0f));
        Assert.That(cameraObject.transform.position.z, Is.EqualTo(-10f));

        targetObject.transform.position = Vector3.zero;
        cameraFollow.Follow(1f);

        Assert.That(cameraObject.transform.position.y, Is.EqualTo(followedY));
    }
}
