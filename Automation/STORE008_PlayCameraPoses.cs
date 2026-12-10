using System.Text;
using UnityEngine;

var sb = new StringBuilder();
var player = GameObject.Find("Player");
if (player == null) return "NO_PLAYER";
var cam = player.GetComponentInChildren<Camera>();
var fpc = player.GetComponent("FirstPersonController") as MonoBehaviour;

// Pose A: look at dining (toward -Z)
player.transform.position = new Vector3(0.2f, 0.02f, -1.1f);
player.transform.rotation = Quaternion.Euler(0, 180, 0); // face dining
if (cam != null) cam.transform.localRotation = Quaternion.Euler(8, 0, 0);
sb.AppendLine("POSE_DINING");

Physics.SyncTransforms();
return sb.ToString();
