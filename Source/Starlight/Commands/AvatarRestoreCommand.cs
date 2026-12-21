using Starlight.Game.Player;
using Starlight.Game.Resources;
using Starlight.Game.World;
using Starlight.Protocol;
using Starlight.Rpc.Proto;
using IMessage = Starlight.Protobuf.Core.IMessage;

namespace Starlight.Commands;

public abstract class AvatarRestoreCommand(PlayerManager players) : ICommand
{
    private const uint AliveLifeState = 1;

    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract string[] Aliases { get; }

    public string Usage => $"{Name} [uid]";

    public async Task ExecuteAsync(CommandContext context, string[] args)
    {
        var player = context.Target ?? context.Invoker;

        if (player is null)
        {
            if (args.Length != 1 || !uint.TryParse(args[0], out var uid) || uid == 0)
            {
                await context.ReplyAsync($"Usage: {Usage}", CommandOutputLevel.Warning);
                return;
            }

            if (!players.TryGet(uid, out player))
            {
                await context.ReplyAsync($"Player '{uid}' is not online.", CommandOutputLevel.Warning);
                return;
            }
        } else if (args.Length > 0)
        {
            await context.ReplyAsync($"Usage: {Name}", CommandOutputLevel.Warning);
            return;
        }

        var restored = 0;

        foreach (var avatar in player.Module<AvatarModule>().Avatars.Values)
        {
            var changes = new Dictionary<uint, float>();

            if (!Restore(avatar, changes) || changes.Count == 0)
                continue;

            restored++;
            await Publish(player, avatar, changes);
        }

        await context.ReplyAsync(Summary(restored, player.Uid),
            restored > 0 ? CommandOutputLevel.Information : CommandOutputLevel.Warning);
    }

    protected abstract bool Restore(Avatar avatar, IDictionary<uint, float> changes);

    protected abstract string Summary(int restored, uint uid);

    private static async Task Publish(IPlayer player, Avatar avatar, Dictionary<uint, float> changes)
    {
        var update = new AvatarFightPropUpdateNotify { AvatarGuid = avatar.Guid };

        foreach (var (property, value) in changes)
        {
            update.FightPropMap.Add(property, value);
        }

        await player.Send(update);

        if (Entity(player, avatar) is not {} entity)
            return;

        var entityUpdate = new EntityFightPropUpdateNotify { EntityId = entity.EntityId };

        foreach (var (property, value) in changes)
        {
            entityUpdate.FightPropMap.Add(property, value);
        }

        await Broadcast(player, entityUpdate);

        if (entity.IsAlive || !changes.ContainsKey((uint)FightProperty.FIGHT_PROP_CUR_HP))
            return;

        entity.Info.LifeState = AliveLifeState;

        await Broadcast(
            player,
            new AvatarLifeStateChangeNotify {
                AvatarGuid = avatar.Guid,
                LifeState = AliveLifeState
            });
    }

    private static AvatarEntity? Entity(IPlayer player, Avatar avatar)
        => player.Module<WorldModule>().Scene?.Entities.Values
            .OfType<AvatarEntity>()
            .FirstOrDefault(entity => entity.Avatar.Guid == avatar.Guid);

    private static async Task Broadcast(IPlayer player, IMessage message)
    {
        if (player.Module<WorldModule>().CurrentWorld is not {} world)
        {
            await player.Send(message);
            return;
        }

        foreach (var peer in world.Peers.Values)
        {
            await peer.Send(message);
        }
    }
}

public sealed class HealCommand(PlayerManager players) : AvatarRestoreCommand(players)
{
    public override string Name => "heal";
    public override string Description => "Restores every owned avatar to full health.";
    public override string[] Aliases => ["hp", "fullheal", "revive"];

    protected override bool Restore(Avatar avatar, IDictionary<uint, float> changes)
    {
        var maxHp = avatar.GetFightProperty(FightProperty.FIGHT_PROP_MAX_HP);

        if (maxHp <= 0f)
            return false;

        avatar.FightPropertyStore.Set(FightProperty.FIGHT_PROP_CUR_HP, maxHp);
        avatar.FightPropertyStore.Set(FightProperty.FIGHT_PROP_CUR_HP_DEBTS, value: 0f);

        changes[(uint)FightProperty.FIGHT_PROP_CUR_HP] = maxHp;
        changes[(uint)FightProperty.FIGHT_PROP_CUR_HP_DEBTS] = 0f;
        return true;
    }

    protected override string Summary(int restored, uint uid)
        => restored > 0 ?
            $"Healed {restored} avatar(s) for {uid}." :
            $"Player {uid} has no avatar to heal.";
}

public sealed class EnergyCommand(PlayerManager players) : AvatarRestoreCommand(players)
{
    private static readonly (FightProperty Max, FightProperty Current)[] EnergyProperties = [
        (FightProperty.FIGHT_PROP_MAX_SPECIAL_ENERGY, FightProperty.FIGHT_PROP_CUR_SPECIAL_ENERGY),
        (FightProperty.FIGHT_PROP_MAX_FIRE_ENERGY, FightProperty.FIGHT_PROP_CUR_FIRE_ENERGY),
        (FightProperty.FIGHT_PROP_MAX_ELEC_ENERGY, FightProperty.FIGHT_PROP_CUR_ELEC_ENERGY),
        (FightProperty.FIGHT_PROP_MAX_WATER_ENERGY, FightProperty.FIGHT_PROP_CUR_WATER_ENERGY),
        (FightProperty.FIGHT_PROP_MAX_GRASS_ENERGY, FightProperty.FIGHT_PROP_CUR_GRASS_ENERGY),
        (FightProperty.FIGHT_PROP_MAX_WIND_ENERGY, FightProperty.FIGHT_PROP_CUR_WIND_ENERGY),
        (FightProperty.FIGHT_PROP_MAX_ICE_ENERGY, FightProperty.FIGHT_PROP_CUR_ICE_ENERGY),
        (FightProperty.FIGHT_PROP_MAX_ROCK_ENERGY, FightProperty.FIGHT_PROP_CUR_ROCK_ENERGY)
    ];

    public override string Name => "er";
    public override string Description => "Refills the elemental burst energy of every owned avatar.";
    public override string[] Aliases => ["energy", "burst", "recharge"];

    protected override bool Restore(Avatar avatar, IDictionary<uint, float> changes)
    {
        foreach (var (max, current) in EnergyProperties)
        {
            if (!avatar.FightPropertyStore.ContainsKey((uint)max))
                continue;

            var maximum = avatar.GetFightProperty(max);

            if (maximum <= 0f)
                continue;

            avatar.FightPropertyStore.Set(current, maximum);
            changes[(uint)current] = maximum;
        }

        return changes.Count > 0;
    }

    protected override string Summary(int restored, uint uid)
        => restored > 0 ?
            $"Refilled burst energy on {restored} avatar(s) for {uid}." :
            $"Player {uid} has no avatar with an elemental burst.";
}
