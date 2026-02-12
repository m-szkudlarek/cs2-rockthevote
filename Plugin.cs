using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using cs2_rockthevote.Features;
using Microsoft.Extensions.DependencyInjection;
using static CounterStrikeSharp.API.Core.Listeners;

namespace cs2_rockthevote
{
    public class PluginDependencyInjection : IPluginServiceCollection<Plugin>
    {
        public void ConfigureServices(IServiceCollection serviceCollection)
        {
            var di = new DependencyManager<Plugin, Config>();
            di.LoadDependencies(typeof(Plugin).Assembly);
            di.AddIt(serviceCollection);
            serviceCollection.AddScoped<StringLocalizer>();
        }
    }

    public partial class Plugin : BasePlugin, IPluginConfig<Config>
    {
        public override string ModuleName => "RockTheVote";
        public override string ModuleVersion => "1.8.5";
        public override string ModuleAuthor => "abnerfs";
        public override string ModuleDescription => "https://github.com/abnerfs/cs2-rockthevote";


        private readonly DependencyManager<Plugin, Config> _dependencyManager;
        private readonly NominationCommand _nominationManager;
        private readonly ChangeMapManager _changeMapManager;
        private readonly VotemapCommand _votemapManager;
        private readonly RockTheVoteCommand _rtvManager;
        private readonly TimeLeftCommand _timeLeft;
        private readonly NextMapCommand _nextMap;

        public Plugin(DependencyManager<Plugin, Config> dependencyManager,
            NominationCommand nominationManager,
            ChangeMapManager changeMapManager,
            VotemapCommand voteMapManager,
            RockTheVoteCommand rtvManager,
            TimeLeftCommand timeLeft,
            NextMapCommand nextMap)
        {
            _dependencyManager = dependencyManager;
            _nominationManager = nominationManager;
            _changeMapManager = changeMapManager;
            _votemapManager = voteMapManager;
            _rtvManager = rtvManager;
            _timeLeft = timeLeft;
            _nextMap = nextMap;
        }

        public Config? Config { get; set; }

        public string Localize(string prefix, string key, params object[] values)
        {
            return $"{Localizer[prefix]} {Localizer[key, values]}";
        }

        public override void Load(bool hotReload)
        {
            _dependencyManager.OnPluginLoad(this);
            RegisterListener<OnMapStart>(_dependencyManager.OnMapStart);
            AddCommandListener("say", OnChatCommand);
            AddCommandListener("say_team", OnChatCommand);
        }

        public override void Unload(bool hotReload)
        {
            RemoveCommandListener("say", OnChatCommand);
            RemoveCommandListener("say_team", OnChatCommand);
        }

        private HookResult OnChatCommand(CCSPlayerController? player, CommandInfo command)
        {
            if (player is null)
                return HookResult.Continue;

            var text = command.GetArg(1).Trim().Trim('"').ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(text))
                return HookResult.Continue;

            if (text == "rtv")
            {
                _rtvManager.CommandHandler(player);
            }
            else if (text.StartsWith("nominate"))
            {
                var map = text.Length > "nominate".Length ? text["nominate".Length..].Trim() : string.Empty;
                _nominationManager.CommandHandler(player, map);
            }
            else if (text.StartsWith("votemap"))
            {
                var map = text.Length > "votemap".Length ? text["votemap".Length..].Trim() : string.Empty;
                _votemapManager.CommandHandler(player, map);
            }
            else if (text == "timeleft")
            {
                _timeLeft.CommandHandler(player);
            }
            else if (text == "nextmap")
            {
                _nextMap.CommandHandler(player);
            }

            return HookResult.Continue;
        }

        public void OnConfigParsed(Config config)
        {
            Config = config;

            if (Config.Version < 9)
                Console.WriteLine("[RockTheVote] please delete it from addons/counterstrikesharp/configs/plugins/RockTheVote and let the plugin recreate it on load");

            if (Config.Version < 7)
                throw new Exception("Your config file is too old, please delete it from addons/counterstrikesharp/configs/plugins/RockTheVote and let the plugin recreate it on load");

            _dependencyManager.OnConfigParsed(config);
        }
    }
}
