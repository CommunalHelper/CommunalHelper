using Celeste.Mod.CommunalHelper.Entities;
using Celeste.Mod.CommunalHelper.Imports;
using Celeste.Mod.Helpers;
using Celeste.Mod.Registry;
using FMOD.Studio;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.Utils;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;

namespace Celeste.Mod.CommunalHelper;

public static class Extensions
{
    public static DynamicData GetData(this Player player) => DynamicData.For(player);

    public static void FlashHair(this Player player)
        => player.GetData().Set("hairFlashTimer", 0.12f);

    public static void LoseDreamSeeds(this Player player)
    {
        Follower[] followers
            = player.Leader.Followers.Where(f => f.Entity is StrawberrySeed seed && seed.Strawberry is DreamStrawberry)
                                   .ToArray();

        foreach (Follower follower in followers)
            player.Leader.LoseFollower(follower);
    }

    public static Color Mult(this Color color, Color other)
    {
        color.R = (byte) (color.R * other.R / 256f);
        color.G = (byte) (color.G * other.G / 256f);
        color.B = (byte) (color.B * other.B / 256f);
        color.A = (byte) (color.A * other.A / 256f);
        return color;
    }

    public static Color? HexColorNullable(this EntityData data, string key)
    {
        if (data.Values.TryGetValue(key, out object value))
        {
            string text = value.ToString();
            if (text.Length is 6 or 7)
            { // we don't care about the '#' character.
                return Calc.HexToColor(text);
            }
        }
        return null;
    }

    public static Vector2 Vector2(this EntityData data, string key, Vector2 defaultValue)
    {
        var split = (data.Values[key] as string).Split(',');
        if (split.Length == 2 && float.TryParse(split[0], out float x) && float.TryParse(split[1], out float y))
        {
            return new Vector2(x, y);
        }
        else if (split.Length == 1 && float.TryParse(split[0], out float z))
        {
            return new Vector2(z, z);
        }
        return defaultValue;
    }
    
    public static Vector2? Vector2Nullable(this EntityData data, string key, Vector2? defaultValue = null)
    {
        var split = (data.Values[key] as string).Split(',');
        if (split.Length == 2 && float.TryParse(split[0], out float x) && float.TryParse(split[1], out float y))
        {
            return new Vector2(x, y);
        }
        else if (split.Length == 1 && float.TryParse(split[0], out float z))
        {
            return new Vector2(z, z);
        }
        return defaultValue;
    }
    
    public static Vector3 Vector3(this EntityData data, string key, Vector3 defaultValue)
    {
        var split = (data.Values[key] as string).Split(',');
        if (split.Length == 3 && float.TryParse(split[0], out float x) && float.TryParse(split[1], out float y) && float.TryParse(split[2], out float z))
        {
            return new Vector3(x, y, z);
        }
        else if (split.Length == 1 && float.TryParse(split[0], out float w))
        {
            return Microsoft.Xna.Framework.Vector3.One * w;
        }
        return defaultValue;
    }
    public static Vector3? Vector3Nullable(this EntityData data, string key, Vector3? defaultValue = null)
    {
        var split = (data.Values[key] as string).Split(',');
        if (split.Length == 3 && float.TryParse(split[0], out float x) && float.TryParse(split[1], out float y) && float.TryParse(split[2], out float z))
        {
            return new Vector3(x, y, z);
        }
        else if (split.Length == 1 && float.TryParse(split[0], out float w))
        {
            return Microsoft.Xna.Framework.Vector3.One * w;
        }
        return defaultValue;
    }

    public static Ease.Easer Easer(this EntityData data, string key, Ease.Easer defaultEaser = null)
        => data.Attr(key) switch
        {
            "Linear" => Ease.Linear,
            "SineIn" => Ease.SineIn,
            "SineOut" => Ease.SineOut,
            "SineInOut" => Ease.SineInOut,
            "QuadIn" => Ease.QuadIn,
            "QuadOut" => Ease.QuadOut,
            "QuadInOut" => Ease.QuadInOut,
            "CubeIn" => Ease.CubeIn,
            "CubeOut" => Ease.CubeOut,
            "CubeInOut" => Ease.CubeInOut,
            "QuintIn" => Ease.QuintIn,
            "QuintOut" => Ease.QuintOut,
            "QuintInOut" => Ease.QuintInOut,
            "ExpoIn" => Ease.ExpoIn,
            "ExpoOut" => Ease.ExpoOut,
            "ExpoInOut" => Ease.ExpoInOut,
            "BackIn" => Ease.BackIn,
            "BackOut" => Ease.BackOut,
            "BackInOut" => Ease.BackInOut,
            "BigBackIn" => Ease.BigBackIn,
            "BigBackOut" => Ease.BigBackOut,
            "BigBackInOut" => Ease.BigBackInOut,
            "ElasticIn" => Ease.ElasticIn,
            "ElasticOut" => Ease.ElasticOut,
            "ElasticInOut" => Ease.ElasticInOut,
            "BounceIn" => Ease.BounceIn,
            "BounceOut" => Ease.BounceOut,
            "BounceInOut" => Ease.BounceInOut,
            _ => defaultEaser ?? Ease.Linear,
        };

    public static Type[] Types(this EntityData data, string key, Type[] defaultValue = null)
    {
        string typesString = data.String(key);
        if (typesString is null)
            return defaultValue ?? [];
        
        string[] types = typesString.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Type[] allTypes = FakeAssembly.GetFakeEntryAssembly().GetTypesSafe();
        
        List<Type> result = [];
        result.AddRange(types.SelectMany(EntityRegistry.GetKnownTypesFromSid));
        result.AddRange(allTypes.Where(t => types.Contains(t.FullName)));
        return result.Distinct().ToArray();
    }

    public static Vector2 CorrectJoystickPrecision(this Vector2 dir)
    {
        if (dir.X != 0f && Math.Abs(dir.X) < 0.001f)
        {
            dir.X = 0f;
            dir.Y = Math.Sign(dir.Y);
        }
        else if (dir.Y != 0f && Math.Abs(dir.Y) < 0.001f)
        {
            dir.Y = 0f;
            dir.X = Math.Sign(dir.X);
        }
        return dir;
    }

    public static void PutInside(this Vector2 pos, Rectangle bounds)
    {
        while (pos.X < bounds.X)
        {
            pos.X += bounds.Width;
        }
        while (pos.X > bounds.X + bounds.Width)
        {
            pos.X -= bounds.Width;
        }
        while (pos.Y < bounds.Y)
        {
            pos.Y += bounds.Height;
        }
        while (pos.Y > bounds.Y + bounds.Height)
        {
            pos.Y -= bounds.Height;
        }
    }

    public static MoveBlock.Directions Direction(this Vector2 vec)
    {
        vec = vec.SafeNormalize();

        if (vec.X > 0)
        {
            return MoveBlock.Directions.Right;
        }
        else if (vec.X < 0)
        {
            return MoveBlock.Directions.Left;
        }
        else if (vec.Y < 0)
        {
            return MoveBlock.Directions.Up;
        }
        else
        {
            return MoveBlock.Directions.Down;
        }
    }

    public static List<Type> GetSubClasses(this Type type)
    {
        List<Type> list = new();
        foreach (Type type2 in FakeAssembly.GetFakeEntryAssembly().GetTypes())
        {
            if (type != type2 && type.IsAssignableFrom(type2))
            {
                list.Add(type2);
            }
        }
        return list;
    }

    public static List<MethodInfo> GetOverrides(this MethodInfo method, bool returnBase)
    {
        List<MethodInfo> list = new();
        if (returnBase)
            list.Add(method);

        foreach (Type subType in method.DeclaringType.GetSubClasses())
        {
            MethodInfo overrideMethod = subType.GetMethod(method.Name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
            if (overrideMethod is not null && overrideMethod.Attributes.HasFlag(MethodAttributes.Virtual) && overrideMethod.GetBaseDefinition() == method)
                list.Add(overrideMethod);

        }
        return list;
    }

    public static MethodInfo GetMethod(this Type type, string name, BindingFlags bindingAttr, bool throwOnNull = false)
    {
        MethodInfo method = type.GetMethod(name, bindingAttr);
        return throwOnNull && method is null
            ? throw new NullReferenceException($"Could not find method {name} in type {type.FullName}")
            : method;
    }

    public static MethodInfo GetMethod(this Type type, string name, Type[] types, bool throwOnNull = false)
    {
        MethodInfo method = type.GetMethod(name, types);
        return throwOnNull && method is null
            ? throw new NullReferenceException($"Could not find method {name}({string.Join<Type>(",", types)}) in type {type.FullName}.")
            : method;
    }

    public static string GetFullName(this MethodInfo method)
    {
        return $"{method.DeclaringType}.{method.Name}";
    }

    // Dream Tunnel Dash related extension methods located in DreamTunnelDash.cs

    internal static bool MoreDashelineLoaded;
    internal static MethodInfo MoreDasheline_GetHairColor;

    public static Color GetHairColor(this Player player, int dashCount)
    {
        if (MoreDashelineLoaded)
            return (Color) MoreDasheline_GetHairColor.Invoke(null, new object[] { player, dashCount });

        bool isBadeline = player.Sprite.Mode == PlayerSpriteMode.MadelineAsBadeline;
        return dashCount switch
        {
            0 => isBadeline ? Player.UsedBadelineHairColor : Player.UsedHairColor,
            1 => isBadeline ? Player.NormalBadelineHairColor : Player.NormalHairColor,
            _ => isBadeline ? Player.TwoDashesBadelineHairColor : Player.TwoDashesHairColor,
        };
    }

    internal static bool CollabUtilsLoaded;
    private static Type t_CollabUtils_MiniHeart;
    internal static Type CollabUtils_MiniHeart
    {
        get => t_CollabUtils_MiniHeart;
        set
        {
            t_CollabUtils_MiniHeart = value;
            m_FindFirst_MiniHeart = typeof(EntityList).GetMethod("FindFirst").MakeGenericMethod(t_CollabUtils_MiniHeart);
        }
    }
    private static MethodInfo m_FindFirst_MiniHeart;

    public static Entity FindFirst_MiniHeart(this EntityList list)
    {
        return CollabUtilsLoaded ? (Entity) m_FindFirst_MiniHeart.Invoke(list, new object[] { }) : null;
    }

    public static bool SatisfiesDependency(EverestModuleMetadata meta, EverestModuleMetadata dependency)
    {
        return meta.Name == dependency.Name && Everest.Loader.VersionSatisfiesDependency(meta.Version, dependency.Version);
    }

    // Modified version of Everest.Loader.DependencyLoaded
    public static bool TryGetModule(EverestModuleMetadata meta, out EverestModule module)
    {
        foreach (EverestModule other in Everest.Modules)
        {
            if (SatisfiesDependency(meta, other.Metadata))
            {
                module = other;
                return true;
            }
        }

        module = null;
        return false;
    }

    #region Collider

    public static T CollideFirst<T, Exclude>(this Entity from) where T : Entity where Exclude : Entity
    {
        List<Entity> list = from.Scene.Tracker.Entities[typeof(Exclude)];
        foreach (Entity entity in from.Scene.Tracker.Entities[typeof(T)])
        {
            if (!list.Contains(entity) && Collide.Check(from, entity))
            {
                return entity as T;
            }
        }
        return null;
    }

    public static T CollideFirst<T, Exclude>(this Entity from, Vector2 at) where T : Entity where Exclude : Entity
    {
        Vector2 position = from.Position;
        from.Position = at;
        T result = CollideFirst<T, Exclude>(from);
        from.Position = position;
        return result;
    }

    public static bool Contains(this Collider container, Collider contained, float padding = 0)
    {
        return container.AbsoluteLeft - padding < contained.AbsoluteLeft && container.AbsoluteTop - padding < contained.AbsoluteTop &&
            container.AbsoluteRight + padding > contained.AbsoluteRight && container.AbsoluteBottom + padding > contained.AbsoluteBottom;
    }

    // Sort of the inverse of CollideCheckOutside
    public static bool CollideCheckOutsideInside(this Entity self, Entity other, Vector2 at)
    {
        return Collide.Check(self, other) ? !Collide.Check(self, other, at) : false;
    }

    #endregion

    #region WallBoosters

    public static bool AttachedWallBoosterCheck(this Player player)
    {
        foreach (AttachedWallBooster wallbooster in player.Scene.Tracker.GetEntities<AttachedWallBooster>())
        {
            if (player.Facing == wallbooster.Facing && player.CollideCheck(wallbooster))
                return true;
        }
        return false;
    }

    #endregion

    public static void PointBounce(this Player player, Vector2 from, float force)
    {
        if (player.StateMachine.State == 2)
        {
            player.StateMachine.State = 0;
        }
        if (player.StateMachine.State == 4 && player.CurrentBooster is not null)
        {
            player.CurrentBooster.PlayerReleased();
        }
        player.RefillDash();
        player.RefillStamina();
        Vector2 vector = (player.Center - from).SafeNormalize();
        if (vector.Y is > (-0.2f) and <= 0.4f)
        {
            vector.Y = -0.2f;
        }
        player.Speed = vector * force;
        player.Speed.X *= 1.5f;
        if (Math.Abs(player.Speed.X) < 100f)
        {
            if (player.Speed.X == 0f)
            {
                player.Speed.X = -(float) player.Facing * 100f;
                return;
            }
            player.Speed.X = Math.Sign(player.Speed.X) * 100f;
        }
    }

    public static void PointBounce(this Holdable holdable, Vector2 from)
    {
        Vector2 vector = (holdable.Entity.Center - from).SafeNormalize();
        if (vector.Y is > (-0.2f) and <= 0.4f)
        {
            vector.Y = -0.2f;
        }
        holdable.Release(vector);
    }

    public static void SetBoosterFacing(this Player player, Vector2 dir, int slices = 16)
    {
        player.Speed = dir;
        player.DashDir = dir.Snapped(slices);
        if (player.DashDir.X != 0.0f)
            player.Facing = (Facings) Math.Sign(player.DashDir.X);
    }

    #region EnumExtensions

    public static StationBlockTrack.TrackSwitchState Invert(this StationBlockTrack.TrackSwitchState state)
    {
        return state switch
        {
            StationBlockTrack.TrackSwitchState.On => StationBlockTrack.TrackSwitchState.Off,
            StationBlockTrack.TrackSwitchState.Off => StationBlockTrack.TrackSwitchState.On,
            _ => throw new NotImplementedException(),
        };
    }

    /// <summary>
    /// Returns the angle corresponding to the appropriate <see cref="MoveBlock.Directions"/> as defined in the <see cref="MoveBlock"/> constructor.
    /// </summary>
    /// <param name="dir"></param>
    /// <returns>Angle in Radians</returns>
    public static float Angle(this MoveBlock.Directions dir)
    {
        return dir switch
        {
            MoveBlock.Directions.Left => (float) Math.PI,
            MoveBlock.Directions.Up => -(float) Math.PI / 2f,
            MoveBlock.Directions.Down => (float) Math.PI / 2f,
            _ => 0f
        };
    }

    /// <summary>
    /// Returns the <see cref="Vector2"/> corresponding to the <see cref="MoveBlock.Directions"/>. Defaults to <see cref="Vector2.UnitX"/>.
    /// </summary>
    /// <param name="dir"></param>
    /// <param name="factor">Factor to multiply the resulting vector by.</param>
    /// <returns></returns>
    public static Vector2 Vector(this MoveBlock.Directions dir, float factor = 1f)
    {
        Vector2 result = dir switch
        {
            MoveBlock.Directions.Up => -Microsoft.Xna.Framework.Vector2.UnitY,
            MoveBlock.Directions.Down => Microsoft.Xna.Framework.Vector2.UnitY,
            MoveBlock.Directions.Left => -Microsoft.Xna.Framework.Vector2.UnitX,
            _ => Microsoft.Xna.Framework.Vector2.UnitX
        };

        return result * factor;
    }

    /// <summary>
    /// Perform the specified <see cref="MoveBlockRedirect.Operations"/> on a <paramref name="value"/> with the second argument of <paramref name="modifier"/>. Defaults to no-op.
    /// </summary>
    /// <param name="op"></param>
    /// <param name="value"></param>
    /// <param name="modifier"></param>
    /// <returns></returns>
    public static float ApplyTo(this MoveBlockRedirect.Operations op, float value, float modifier)
    {
        return op switch
        {
            MoveBlockRedirect.Operations.Add => value + modifier,
            MoveBlockRedirect.Operations.Subtract => value - modifier,
            MoveBlockRedirect.Operations.Multiply => value * modifier,
            _ => value
        };
    }

    #endregion

    private static readonly MethodInfo m_TagLists_EntityAdded = typeof(TagLists).GetMethod("EntityAdded", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly MethodInfo m_Tracker_EntityAdded = typeof(Tracker).GetMethod("EntityAdded", BindingFlags.NonPublic | BindingFlags.Instance);

    public static void ForceAdd(this EntityList list, params Entity[] entities)
    {
        DynamicData listData = DynamicData.For(list);
        HashSet<Entity> current = listData.Get<HashSet<Entity>>("current");
        List<Entity> listEntities = listData.Get<List<Entity>>("entities");
        Scene scene = list.Scene;

        foreach (Entity entity in entities)
        {
            if (!current.Contains(entity))
            {
                current.Add(entity);
                listEntities.Add(entity);
                if (scene is not null)
                {
                    m_TagLists_EntityAdded.Invoke(scene.TagLists, new object[] { entity });
                    m_Tracker_EntityAdded.Invoke(scene.Tracker, new object[] { entity });
                    entity.Added(scene);
                }
            }
        }

        listEntities.Sort(EntityList.CompareDepth);

        foreach (Entity entity in entities)
        {
            if (entity.Scene == scene)
                entity.Awake(scene);
        }
    }

    public static Vector2 PutInside(this Entity entity, Vector2 pos)
    {
        while (pos.X < entity.X)
        {
            pos.X += entity.Width;
        }
        while (pos.X > entity.X + entity.Width)
        {
            pos.X -= entity.Width;
        }
        while (pos.Y < entity.Y)
        {
            pos.Y += entity.Height;
        }
        while (pos.Y > entity.Y + entity.Height)
        {
            pos.Y -= entity.Height;
        }
        return pos;
    }

    public static void DrawOutlineOnlyCentered(this MTexture mTexture, Vector2 position, Vector2 scale, float rotation)
    {
        float scaleFix = mTexture.ScaleFix;
        scale *= scaleFix;
        Rectangle clipRect = mTexture.ClipRect;
        Vector2 origin = (mTexture.Center - mTexture.DrawOffset) / scaleFix;
        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                if (i != 0 || j != 0)
                {
                    Draw.SpriteBatch.Draw(mTexture.Texture.Texture_Safe, position + new Vector2(i, j), clipRect, Color.Black, rotation, origin, scale, SpriteEffects.None, 0f);
                }
            }
        }
    }

    public static Rectangle GetBounds(this Camera camera)
    {
        int top = (int) camera.Top;
        int bottom = (int) camera.Bottom;
        int left = (int) camera.Left;
        int right = (int) camera.Right;

        return new(left, top, right - left, bottom - top);
    }

    public static bool Collides(this Camera self, Entity entity, Collider collider = null, float extend = 32f)
    {
        collider ??= entity.Collider;
        return entity.Position.X + collider.Right >= self.Left - extend &&
               entity.Position.X + collider.Left <= self.Right + extend &&
               entity.Position.Y + collider.Bottom >= self.Top - extend &&
               entity.Position.Y + collider.Top <= self.Bottom + extend;
    }

    public static bool Contains(this Camera self, Vector2 point, float extend = 32f) =>
        point.X >= self.Left - extend &&
        point.X <= self.Right + extend &&
        point.Y >= self.Top - extend &&
        point.Y <= self.Bottom + extend;

    public static TextMenuExt.OptionSubMenu Add(this TextMenuExt.OptionSubMenu menu, string label, params TextMenu.Item[] items)
    {
        return menu.Add(label, new List<TextMenu.Item>(items));
    }

    #region Loading custom packed Atlases

    public static Atlas CreateEmptyAtlas()
    {
        return new() { Sources = new() };
    }

    public static Atlas LoadAtlasFromMod(string path, Atlas.AtlasDataFormat format)
    {
        Atlas atlas = CreateEmptyAtlas();

        if (Everest.Content.Map.TryGetValue(path, out ModAsset asset))
        {
            string directory = Path.GetDirectoryName(path);

            switch (format)
            {
                case Atlas.AtlasDataFormat.CrunchXml:
                {
                    XmlDocument xml = new();
                    xml.Load(asset.Stream);
                    atlas.LoadXmlData(xml, directory);
                    break;
                }

                default:
                    throw new NotImplementedException($"Loading {format} atlases from mods is not implemented.");
            }
        }
        else
            throw new($"Could not find mod asset with path '{path}'!");

        return atlas;
    }

    /// <summary>
    /// Loads atlas data from an XML document into a given empty atlas.
    /// <para/> See <see href="https://github.com/ChevyRay/crunch"/>.
    /// </summary>
    /// <param name="atlas">The empty atlas into which textures are put.</param>
    /// <param name="xml">The XML document containing the altas data.</param>
    /// <param name="directory">The directory used to look up images references in the XML.</param>
    public static void LoadXmlData(this Atlas atlas, XmlDocument xml, string directory)
    {
        foreach (XmlElement tex in xml["atlas"])
        {
            string sourcePath = Path.Combine(directory, tex.GetAttribute("n")).Replace('\\', '/');

            if (Everest.Content.Map.TryGetValue(sourcePath, out ModAsset asset))
            {
                VirtualTexture virtualTexture = VirtualContent.CreateTexture(asset);
                MTexture source = new(virtualTexture)
                {
                    Atlas = atlas
                };
                atlas.Sources.Add(virtualTexture);

                foreach (XmlElement img in tex)
                {
                    string name = img.Attr("n");
                    int x = img.AttrInt("x");
                    int y = img.AttrInt("y");
                    int w = img.AttrInt("w");
                    int h = img.AttrInt("h");
                    Rectangle rect = new(x, y, w, h);

                    if (img.HasAttr("fx"))
                    {
                        int fx = img.AttrInt("fx");
                        int fy = img.AttrInt("fy");
                        int fw = img.AttrInt("fw");
                        int fh = img.AttrInt("fh");
                        atlas.Textures[name] = new(source, name, rect, new Vector2(-fx, -fy), fw, fh);
                    }
                    else
                        atlas.Textures[name] = new(source, name, rect);
                }
            }
            else
                throw new($"Could not find atlas source image at '{sourcePath}'!");
        }
    }

    #endregion

    #region GravityHelper utilities

    public static GravityType GetGravity(this Actor actor)
    {
        return (GravityType) (GravityHelper.GetActorGravity?.Invoke(actor) ?? 0);
    }

    public static bool IsInverted(this Actor actor)
    {
        return GravityHelper.IsActorInverted?.Invoke(actor) ?? false;
    }

    #endregion

    #region 3D-arrays

    public static T[,,] RotateXCounterclockwise<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sy, sz, sx];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[y, z, x] = array[z, sy - y - 1, x];
        return result;
    }

    public static T[,,] RotateXClockwise<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sy, sz, sx];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[y, z, x] = array[sz - z - 1, y, x];
        return result;
    }

    public static T[,,] MirrorAboutX<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sz, sy, sx];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[z, y, x] = array[sz - z - 1, sy - y - 1, x];
        return result;
    }

    public static T[,,] RotateYCounterclockwise<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sx, sy, sz];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[x, y, z] = array[z, y, sx - x - 1];
        return result;
    }

    public static T[,,] RotateYClockwise<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sx, sy, sz];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[x, y, z] = array[sz - z - 1, y, x];
        return result;
    }

    public static T[,,] MirrorAboutY<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sz, sy, sx];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[z, y, x] = array[sz - z - 1, y, sx - x - 1];
        return result;
    }

    public static T[,,] RotateZCounterclockwise<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sz, sx, sy];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[z, x, y] = array[z, sy - y - 1, x];
        return result;
    }

    public static T[,,] RotateZClockwise<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sz, sx, sy];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[z, x, y] = array[z, y, sx - x - 1];
        return result;
    }

    public static T[,,] MirrorAboutZ<T>(this T[,,] array)
    {
        int sz = array.GetLength(0), sy = array.GetLength(1), sx = array.GetLength(2);
        T[,,] result = new T[sz, sy, sx];
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    result[z, y, x] = array[z, sy - y - 1, sx - x - 1];
        return result;
    }

    #endregion

    public static XmlDocument LoadXML(this ModAsset asset)
    {
        XmlDocument xml = new();
        xml.Load(asset.Stream);
        return xml;
    }

    public static Vector2 XY(this Vector3 v) => new(v.X, v.Y);

    public static Vector3 Sign(this Vector3 v)
        => new(Math.Sign(v.X), Math.Sign(v.Y), Math.Sign(v.Z));

    public static Vector3 Abs(this Vector3 v)
        => new(Math.Abs(v.X), Math.Abs(v.Y), Math.Abs(v.Z));

    public static Vector3 Floor(this Vector3 v)
        => new((float) Math.Floor(v.X), (float) Math.Floor(v.Y), (float) Math.Floor(v.Z));

    public static void Rewind(this SoundSource sfx)
        => DynamicData.For(sfx)
                      .Get<EventInstance>("instance")
                      .setTimelinePosition(0);

    public static void DrawIfInRect(this MTexture mTexture, Rectangle rect, Vector2 pos, Vector2 origin, Color color)
    {
        if (rect.Contains(new Rectangle((int) pos.X - (int) origin.X, (int) pos.Y - (int) origin.Y, mTexture.Width, mTexture.Height)))
            mTexture.Draw(pos, origin, color);
    }

    public static T AttrEnum<T>(this BinaryPacker.Element el, string name, T defaultValue) where T : struct, Enum
    {
        return el.Attributes.TryGetValue(name, out object value)
               && Enum.TryParse(value.ToString(), true, out T result) ? result : defaultValue;
    }
    
    #region ILCursor extensions
    
    /// <summary>
    /// Go to the next match of a given IL sequence, allowing up to <paramref name="maxInstructionSpread"/> instructions of tolerance if the instructions are not sequential (i.e. if something else hooks the same sequence).
    /// </summary>
    /// <param name="cursor">The IL cursor to look for a match in.</param>
    /// <param name="moveType">The move type to use.</param>
    /// <param name="maxInstructionSpread">The amount of instructions between predicate matches to still consider as a successful match.</param>
    /// <param name="predicates">The IL instructions to match against.</param>
    /// <remarks>
    /// This function picks the first match, which might not have the least possible instruction spread.<br/>
    /// For that, see <see cref="Helpers.ILCursorExtensions.TryGotoNextBestFit(ILCursor,MoveType,int,Func&lt;Instruction,bool&gt;[])"/>.
    /// </remarks>
    /// <returns>Whether a match has been found, and the cursor has been moved.</returns>
    public static bool TryGotoNextFirstFit(this ILCursor cursor, MoveType moveType, int maxInstructionSpread, params Func<Instruction, bool>[] predicates)
    {
        if (predicates.Length == 0)
        {
            throw new ArgumentException("No predicates given.");
        }

        if (predicates.Length == 1)
        {
            return cursor.TryGotoNext(moveType, predicates[0]);
        }

        int matchFrom = -1, matchTo = -1;
        while (cursor.TryGotoNext(MoveType.Before, predicates[0]))
        {
            matchFrom = cursor.Index++;
            bool flag = true;
            for (int i = 1; i < predicates.Length; i++)
            {
                Func<Instruction, bool> func = predicates[i];
                int index = cursor.Index;
                if (!cursor.TryGotoNext(MoveType.After, func))
                {
                    flag = false;
                    break;
                }

                int instructionSpread = cursor.Index - index;
                if (instructionSpread > maxInstructionSpread)
                {
                    flag = false;
                    break;
                }
            }

            if (flag)
            {
                matchTo = cursor.Index;
                break;
            }

            cursor.Index = matchFrom + 1;
        }

        if (matchFrom == -1 || matchTo == -1)
        {
            return false;
        }

        cursor.Index = moveType != MoveType.After ? matchFrom : matchTo;
        if (moveType == MoveType.AfterLabel)
        {
            cursor.MoveAfterLabels();
        }

        return true;
    }
    
    /// <summary>
    /// Go to the previous match of a given IL sequence, allowing up to <paramref name="maxInstructionSpread"/> instructions of tolerance if the instructions are not sequential (i.e. if something else hooks the same sequence).
    /// </summary>
    /// <param name="cursor">The IL cursor to look for a match in.</param>
    /// <param name="moveType">The move type to use.</param>
    /// <param name="maxInstructionSpread">The amount of instructions between predicate matches to still consider as a successful match.</param>
    /// <param name="predicates">The IL instructions to match against.</param>
    /// <remarks>
    /// This function picks the first match, which might not have the least possible instruction spread.<br/>
    /// For that, see <see cref="Helpers.ILCursorExtensions.TryGotoPrevBestFit(ILCursor,MoveType,int,Func&lt;Instruction,bool&gt;[])"/>.
    /// </remarks>
    /// <returns>Whether a match has been found, and the cursor has been moved.</returns>
    public static bool TryGotoPrevFirstFit(this ILCursor cursor, MoveType moveType, int maxInstructionSpread, params Func<Instruction, bool>[] predicates)
    {
        if (predicates.Length == 0)
        {
            throw new ArgumentException("No predicates given.");
        }

        if (predicates.Length == 1)
        {
            return cursor.TryGotoPrev(moveType, predicates[0]);
        }

        int matchFrom = -1, matchTo = -1;
        while (cursor.TryGotoPrev(MoveType.Before, predicates[0]))
        {
            matchFrom = cursor.Index++;
            bool flag = true;
            for (int i = 1; i < predicates.Length; i++)
            {
                Func<Instruction, bool> func = predicates[i];
                int index = cursor.Index;
                if (!cursor.TryGotoNext(MoveType.After, func))
                {
                    flag = false;
                    break;
                }

                int instructionSpread = cursor.Index - index;
                if (instructionSpread > maxInstructionSpread)
                {
                    flag = false;
                    break;
                }
            }

            if (flag)
            {
                matchTo = cursor.Index;
                break;
            }

            cursor.Index = matchFrom;
        }

        if (matchFrom == -1 || matchTo == -1)
        {
            return false;
        }

        cursor.Index = moveType != MoveType.After ? matchFrom : matchTo;
        if (moveType == MoveType.AfterLabel)
        {
            cursor.MoveAfterLabels();
        }

        return true;
    }

    /// <summary>
    /// Go to the next match of a given IL sequence, allowing up to <paramref name="maxInstructionSpread"/> instructions of tolerance if the instructions are not sequential (i.e. if something else hooks the same sequence), checking the match in reverse order.
    /// </summary>
    /// <param name="cursor">The IL cursor to look for a match in.</param>
    /// <param name="moveType">The move type to use.</param>
    /// <param name="maxInstructionSpread">The amount of instructions between predicate matches to still consider as a successful match.</param>
    /// <param name="predicates">The IL instructions to match against.</param>
    /// <remarks>
    /// This function picks the first match, which might not have the least possible instruction spread.<br/>
    /// For that, see <see cref="Helpers.ILCursorExtensions.TryGotoNextBestFit(ILCursor,MoveType,int,Func&lt;Instruction,bool&gt;[])"/>.<br/>
    /// This function also checks its match predicates in reverse order, starting from the last.<br/>
    /// If you do not want this behavior, see <see cref="TryGotoNextFirstFit"/>.
    /// </remarks>
    /// <returns>Whether a match has been found, and the cursor has been moved.</returns>
    public static bool TryGotoNextFirstFitReversed(this ILCursor cursor, MoveType moveType, int maxInstructionSpread, params Func<Instruction, bool>[] predicates)
    {
        if (predicates.Length == 0)
        {
            throw new ArgumentException("No predicates given.");
        }

        if (predicates.Length == 1)
        {
            return cursor.TryGotoNext(moveType, predicates[0]);
        }

        int matchFrom = -1, matchTo = -1;
        while (cursor.TryGotoNext(MoveType.Before, predicates[^1]))
        {
            matchTo = cursor.Index + 1;
            bool flag = true;
            for (int i = predicates.Length - 2; i >= 0; i--)
            {
                Func<Instruction, bool> func = predicates[i];
                int index = cursor.Index;
                if (!cursor.TryGotoPrev(MoveType.Before, func))
                {
                    flag = false;
                    break;
                }

                int instructionSpread = index - cursor.Index;
                if (instructionSpread > maxInstructionSpread)
                {
                    flag = false;
                    break;
                }
            }

            if (flag)
            {
                matchFrom = cursor.Index;
                break;
            }

            cursor.Index = matchTo + 1;
        }

        if (matchFrom == -1 || matchTo == -1)
        {
            return false;
        }

        cursor.Index = moveType != MoveType.After ? matchFrom : matchTo;
        if (moveType == MoveType.AfterLabel)
        {
            cursor.MoveAfterLabels();
        }

        return true;
    }

    /// <summary>
    /// Go to the previous match of a given IL sequence, allowing up to <paramref name="maxInstructionSpread"/> instructions of tolerance if the instructions are not sequential (i.e. if something else hooks the same sequence), checking the match in reverse order.
    /// </summary>
    /// <param name="cursor">The IL cursor to look for a match in.</param>
    /// <param name="moveType">The move type to use.</param>
    /// <param name="maxInstructionSpread">The amount of instructions between predicate matches to still consider as a successful match.</param>
    /// <param name="predicates">The IL instructions to match against.</param>
    /// <remarks>
    /// This function picks the first match, which might not have the least possible instruction spread.<br/>
    /// For that, see <see cref="Helpers.ILCursorExtensions.TryGotoPrevBestFit(ILCursor,MoveType,int,Func&lt;Instruction,bool&gt;[])"/>.<br/>
    /// This function also checks its match predicates in reverse order, starting from the last.<br/>
    /// If you do not want this behavior, see <see cref="TryGotoNextFirstFit"/>.
    /// </remarks>
    /// <returns>Whether a match has been found, and the cursor has been moved.</returns>
    public static bool TryGotoPrevFirstFitReversed(this ILCursor cursor, MoveType moveType, int maxInstructionSpread, params Func<Instruction, bool>[] predicates)
    {
        if (predicates.Length == 0)
        {
            throw new ArgumentException("No predicates given.");
        }

        if (predicates.Length == 1)
        {
            return cursor.TryGotoPrev(moveType, predicates[0]);
        }

        int matchFrom = -1, matchTo = -1;
        while (cursor.TryGotoPrev(MoveType.Before, predicates[^1]))
        {
            matchTo = cursor.Index + 1;
            bool flag = true;
            for (int i = predicates.Length - 2; i >= 0; i--)
            {
                Func<Instruction, bool> func = predicates[i];
                int index = cursor.Index;
                if (!cursor.TryGotoPrev(MoveType.Before, func))
                {
                    flag = false;
                    break;
                }

                int instructionSpread = index - cursor.Index;
                if (instructionSpread > maxInstructionSpread)
                {
                    flag = false;
                    break;
                }
            }

            if (flag)
            {
                matchFrom = cursor.Index;
                break;
            }

            cursor.Index = matchFrom;
        }

        if (matchFrom == -1 || matchTo == -1)
        {
            return false;
        }

        cursor.Index = moveType != MoveType.After ? matchFrom : matchTo;
        if (moveType == MoveType.AfterLabel)
        {
            cursor.MoveAfterLabels();
        }

        return true;
    }
    
    #endregion
    
    public static bool CollideCheckWhere<T>(this Entity entity, Func<T, bool> predicate, Vector2? at = null) where T : Entity
    {
        List<Entity> toCollide = entity.Scene.Tracker.Entities[typeof(T)];
        return toCollide.Cast<T>().Any(e =>
            predicate(e)
            && (at is { } v
                ? Collide.Check(entity, e, v)
                : Collide.Check(entity, e)));
    }
    
    public static T CollideFirstWhere<T>(this Entity entity, Func<T, bool> predicate, Vector2? at = null) where T : Entity
    {
        List<Entity> toCollide = entity.Scene.Tracker.Entities[typeof(T)];
        return toCollide.Cast<T>().FirstOrDefault(e =>
            predicate(e)
            && (at is { } v
                ? Collide.Check(entity, e, v)
                : Collide.Check(entity, e)));
    }
    
    public static bool CollideCheckWhere<T>(this Scene scene, Func<T, bool> predicate, Vector2 at) where T : Entity
    {
        List<Entity> toCollide = scene.Tracker.Entities[typeof(T)];
        return toCollide.Cast<T>().Any(e =>
            predicate(e)
            && Collide.CheckPoint(e, at));
    }
    
    public static T CollideFirstWhere<T>(this Scene scene, Func<T, bool> predicate, Vector2 at) where T : Entity
    {
        List<Entity> toCollide = scene.Tracker.Entities[typeof(T)];
        return toCollide.Cast<T>().FirstOrDefault(e =>
            predicate(e)
            && Collide.CheckPoint(e, at));
    }

    public static T CollideFirstOutsideWhere<T>(this Entity entity, Func<T, bool> predicate, Vector2 at) where T : Entity
    {
        List<Entity> toCollide = entity.Scene.Tracker.Entities[typeof(T)];
        return toCollide.Cast<T>().FirstOrDefault(e =>
            predicate(e)
            && !Collide.Check(entity, e)
            && Collide.Check(entity, e, at));
    }

    public static bool MoveHCollideSolidsExcluding(this Platform entity, Type[] ignores, float moveH)
    {
        if (ignores.Length == 0)
        {
            return entity.MoveHCollideSolids(moveH, false, null);
        }

        if (Engine.DeltaTime == 0f)
        {
            entity.LiftSpeed.X = 0f;
        }
        else
        {
            entity.LiftSpeed.X = moveH / Engine.DeltaTime;
        }
        entity.movementCounter.X += moveH;
        int num = (int)Math.Round(entity.movementCounter.X);
        if (num != 0)
        {
            entity.movementCounter.X -= num;
            float x = entity.X;
            int sign = Math.Sign(num);
            int num2 = 0;
            Solid solid = null;
            while (num != 0)
            {
                solid = entity.CollideFirstWhere<Solid>(NotIgnored, entity.Position + Microsoft.Xna.Framework.Vector2.UnitX * sign);
                if (solid != null)
                {
                    break;
                }
                num2 += sign;
                num -= sign;
                entity.X += sign;
            }
            entity.X = x;
            entity.MoveHExact(num2);
            return solid != null;
        }
        return false;

        bool NotIgnored(Solid s)
            => !ignores.Contains(s.GetType());
    }
    
    public static bool MoveVCollideSolidsExcluding(this Platform entity, Type[] ignores, float moveV)
    {
        if (ignores.Length == 0)
        {
            return entity.MoveVCollideSolids(moveV, false, null);
        }

        if (Engine.DeltaTime == 0f)
        {
            entity.LiftSpeed.Y = 0f;
        }
        else
        {
            entity.LiftSpeed.Y = moveV / Engine.DeltaTime;
        }
        entity.movementCounter.Y += moveV;
        int num = (int)Math.Round(entity.movementCounter.Y);
        if (num != 0)
        {
            entity.movementCounter.Y -= num;
            float y = entity.Y;
            int sign = Math.Sign(num);
            int num2 = 0;
            Platform platform = null;
            while (num != 0)
            {
                platform = entity.CollideFirstWhere<Solid>(NotIgnoredSolid, entity.Position + Microsoft.Xna.Framework.Vector2.UnitY * sign);
                if (platform != null)
                {
                    break;
                }
                if (num > 0)
                {
                    platform = entity.CollideFirstOutsideWhere<JumpThru>(NotIgnoredJumpThru, entity.Position + Microsoft.Xna.Framework.Vector2.UnitY * sign);
                    if (platform != null)
                    {
                        break;
                    }
                }
                num2 += sign;
                num -= sign;
                entity.Y += sign;
            }
            entity.Y = y;
            entity.MoveVExact(num2);
            return platform != null;
        }
        return false;
        
        bool NotIgnoredSolid(Solid s)
            => !ignores.Contains(s.GetType());
        bool NotIgnoredJumpThru(JumpThru jt)
            => !ignores.Contains(jt.GetType());
    }

    public class ComponentListLock : IDisposable
    {
        private ComponentList list;
        private ComponentList.LockModes prev;

        public ComponentListLock(ComponentList list)
        {
            this.list = list;

            prev = list.LockMode;
            list.LockMode = ComponentList.LockModes.Locked;
        }

        public void Dispose()
        {
            list.LockMode = prev;
            list = null;

            GC.SuppressFinalize(this);
        }
    }

    public static ComponentListLock Lock(this ComponentList list)
        => new(list);
}
