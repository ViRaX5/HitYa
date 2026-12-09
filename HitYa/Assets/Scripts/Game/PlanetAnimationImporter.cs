#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.UI;

// Import packed PNG frames as a sprite animation for the planet's UI Image.
[ScriptedImporter(1, "planetanim")]
public class PlanetAnimationImporter : ScriptedImporter
{
    const int FramesPerSecond = 12;

    public override void OnImportAsset(AssetImportContext context)
    {
        string animationName = Path.GetFileNameWithoutExtension(context.assetPath);
        using var archive = ZipFile.OpenRead(context.assetPath);
        var frames = archive.Entries
            .Where(frame => frame.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .OrderBy(frame => frame.Name, StringComparer.Ordinal)
            .ToArray();

        if (frames.Length == 0)
        {
            context.LogImportError("The planet animation has no PNG frames.");
            return;
        }

        TextureFormat format = context.selectedBuildTarget == BuildTarget.Android
            ? TextureFormat.ASTC_6x6
            : TextureFormat.BC7;
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
        {
            using var frame = frames[i].Open();
            using var png = new MemoryStream();
            frame.CopyTo(png);

            string frameName = Path.GetFileNameWithoutExtension(frames[i].Name);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(png.ToArray()))
            {
                DestroyImmediate(texture);
                context.LogImportError($"Could not read planet frame {frames[i].Name}.");
                return;
            }

            texture.name = frameName;
            texture.wrapMode = TextureWrapMode.Clamp;
            EditorUtility.CompressTexture(texture, format, TextureCompressionQuality.Best);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = frameName;

            context.AddObjectToAsset("texture-" + frameName, texture);
            context.AddObjectToAsset("sprite-" + frameName, sprite);
            keys[i] = new ObjectReferenceKeyframe { time = i / (float)FramesPerSecond, value = sprite };
        }

        keys[frames.Length] = new ObjectReferenceKeyframe
        {
            time = frames.Length / (float)FramesPerSecond,
            value = keys[frames.Length - 1].value
        };
        var clip = new AnimationClip { name = animationName, frameRate = FramesPerSecond };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var state = new AnimatorState { name = "Coloring", motion = clip };
        var stateMachine = new AnimatorStateMachine
        {
            name = "Base Layer",
            states = new[] { new ChildAnimatorState { state = state } },
            defaultState = state
        };
        var controller = new AnimatorController
        {
            name = animationName,
            layers = new[]
            {
                new AnimatorControllerLayer { name = "Base Layer", defaultWeight = 1f, stateMachine = stateMachine }
            }
        };

        context.AddObjectToAsset("clip", clip);
        context.AddObjectToAsset("controller", controller);
        context.AddObjectToAsset("state-machine", stateMachine);
        context.AddObjectToAsset("state", state);
        context.SetMainObject(clip);
    }
}
#endif
