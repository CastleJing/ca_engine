#region Copyright & License Information
/*
 * Copyright (c) The OpenRA Developers and Contributors
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion

using System.Collections.Generic;

namespace OpenRA.Network
{
	/// <summary>Maps server notification keys and argument names between current and upstream v1.10 protocols.</summary>
	internal static class LegacyServerMessages
	{
		static readonly Dictionary<string, string> LegacyKeys = new()
		{
			["Game-Common-Server-BanPlayer"] = "notification-temp-ban",
			["Game-Common-Server-CannotAddBotToPlayerSolt"] = "notification-invalid-bot-slot",
			["Game-Common-Server-CannotChangedMarkedReady"] = "notification-state-unchanged-ready",
			["Game-Common-Server-CannotChangedStarted"] = "notification-state-unchanged-game-started",
			["Game-Common-Server-CannotParseTeamNumber"] = "notification-error-number-teams",
			["Game-Common-Server-ConfigCannotChange"] = "notification-option-locked",
			["Game-Common-Server-ConnectProblem"] = "notification-connection-problems",
			["Game-Common-Server-GameOffline"] = "notification-game-offline",
			["Game-Common-Server-HostCannotKickSelf"] = "notification-kick-self",
			["Game-Common-Server-HostOnly"] = "notification-requires-host",
			["Game-Common-Server-HostOnlyCleanSpawn"] = "notification-admin-clear-spawn",
			["Game-Common-Server-HostOnlyConfig"] = "notification-admin-change-configuration",
			["Game-Common-Server-HostOnlyKick"] = "notification-admin-kick",
			["Game-Common-Server-HostOnlyLobbyInfo"] = "notification-admin-lobby-info",
			["Game-Common-Server-HostOnlyMakeHost"] = "notification-admin-transfer-admin",
			["Game-Common-Server-HostOnlyMap"] = "notification-admin-change-map",
			["Game-Common-Server-HostOnlyMoveToSpectators"] = "notification-admin-move-spectators",
			["Game-Common-Server-HostOnlyOption"] = "notification-admin-option",
			["Game-Common-Server-HostOnlyStart"] = "notification-admin-start-game",
			["Game-Common-Server-InvalidBot"] = "notification-invalid-bot-type",
			["Game-Common-Server-InvalidConfigCommand"] = "notification-invalid-configuration-command",
			["Game-Common-Server-InvalidFaction"] = "notification-invalid-faction-selected",
			["Game-Common-Server-InvalidLobbyInfo"] = "notification-invalid-lobby-info",
			["Game-Common-Server-KickAfterStartRestricted"] = "notification-no-kick-game-started",
			["Game-Common-Server-KickNoPlayerHere"] = "notification-empty-slot",
			["Game-Common-Server-KickPlayer"] = "notification-admin-kicked",
			["Game-Common-Server-KickedAnnouncement"] = "notification-kicked",
			["Game-Common-Server-LobbySettingNotification"] = "notification-lobby-option",
			["Game-Common-Server-MalformedCommand"] = "notification-malformed-command",
			["Game-Common-Server-MapChanged"] = "notification-changed-map",
			["Game-Common-Server-MapNotOnServer"] = "notification-unknown-map",
			["Game-Common-Server-MasterServerConnected"] = "notification-master-server-connected",
			["Game-Common-Server-MasterServerDisconnected"] = "notification-master-server-error",
			["Game-Common-Server-MorePlayerNeeded"] = "notification-no-start-until-required-slots-full",
			["Game-Common-Server-MoreSlotNeeded"] = "notification-insufficient-enabled-spawn-points",
			["Game-Common-Server-MoveToSpectators"] = "notification-move-spectators",
			["Game-Common-Server-NoPlayersToStart"] = "notification-no-start-without-players",
			["Game-Common-Server-Rename"] = "notification-nick-changed",
			["Game-Common-Server-SearchingMap"] = "notification-searching-map",
			["Game-Common-Server-SlotClosedByHost"] = "notification-slot-closed",
			["Game-Common-Server-SpawnLocked"] = "notification-spawn-locked",
			["Game-Common-Server-SpawnPlayerHere"] = "notification-spawn-occupied",
			["Game-Common-Server-Timeout"] = "notification-player-dropped",
			["Game-Common-Server-Timeout2"] = "notification-timeout-dropped",
			["Game-Common-Server-Timeout3"] = "notification-timeout-dropped-in",
			["Game-Common-Server-VoteKickDisabled"] = "notification-vote-kick-disabled",
			["Game-Common-Server-Warning-Error"] = "notification-invalid-error-code",
			["Game-Common-Server-Warning-Name"] = "notification-blacklisted-server-name",
			["Game-Common-Server-Warning-Port"] = "notification-no-port-forward",
			["Game-PlayerMessageTracker-ChatTemporaryDisabled"] = "notification-chat-temp-disabled",
			["Game-Server-BotDisable"] = "notification-map-bots-disabled",
			["Game-Server-ChangeAdmin"] = "notification-new-admin",
			["Game-Server-CustomRules"] = "notification-custom-rules",
			["Game-Server-GameStartedAnnouncement"] = "notification-game-started",
			["Game-Server-Handshake-Banned"] = "notification-you-were-banned",
			["Game-Server-Handshake-GameAlreadyStarted"] = "notification-error-game-started",
			["Game-Server-Handshake-GameFull"] = "notification-game-full",
			["Game-Server-Handshake-IncompatibleMod"] = "notification-incompatible-mod",
			["Game-Server-Handshake-IncompatibleProtocol"] = "notification-incompatible-protocol",
			["Game-Server-Handshake-IncompatibleVersion"] = "notification-incompatible-version",
			["Game-Server-Handshake-IncorrectPassword"] = "notification-incorrect-password",
			["Game-Server-Handshake-NoPermission"] = "notification-no-permission-to-join",
			["Game-Server-Handshake-RequiresAuthentication"] = "notification-requires-authentication",
			["Game-Server-Handshake-RequiresPassword"] = "notification-requires-password",
			["Game-Server-Handshake-TempBanned"] = "notification-you-were-temp-banned",
			["Game-Server-JoninGame"] = "notification-joined",
			["Game-Server-LeftLobby"] = "notification-lobby-disconnected",
			["Game-Server-ObserverDisconnected"] = "notification-observer-disconnected",
			["Game-Server-PlayerDisconnected"] = "notification-player-disconnected",
			["Game-Server-PlayerTeamDisconnected"] = "notification-team-player-disconnected",
			["Game-Server-TwoMenReq"] = "notification-two-humans-required",
			["Game-Server-UnknownCommand"] = "notification-unknown-server-command",
			["Game-Server-YouWereKicked"] = "notification-you-were-kicked",
			["Game-Trait-LobbyOption-Message"] = "notification-option-changed",
			["Game-UnitOrders-GameSave"] = "notification-game-saved",
			["Game-UnitOrders-GameStart"] = "notification-game-has-started",
			["Game-UnitOrders-Pause"] = "notification-game-paused",
			["Game-UnitOrders-Unpause"] = "notification-game-unpaused",
			["Game-VoteKickTracker-AlreadyVoted"] = "notification-kick-already-voted",
			["Game-VoteKickTracker-Ended"] = "notification-vote-kick-ended",
			["Game-VoteKickTracker-InProgress"] = "notification-vote-kick-in-progress",
			["Game-VoteKickTracker-InsufficientVotes"] = "notification-insufficient-votes-to-kick",
			["Game-VoteKickTracker-Started"] = "notification-vote-kick-started",
			["Game-VoteKickTracker-UnableToStartVote"] = "notification-unable-to-start-a-vote",
		};

		static readonly Dictionary<string, Dictionary<string, string>> LegacyArguments = new()
		{
			["Game-Common-Server-BanPlayer"] = new Dictionary<string, string>
		{
			["bannedPlayer"] = "player",
			["player"] = "admin",
		},
			["Game-Common-Server-CannotChangedStarted"] = new Dictionary<string, string>
		{
			["0"] = "command",
		},
			["Game-Common-Server-CannotParseTeamNumber"] = new Dictionary<string, string>
		{
			["0"] = "raw",
		},
			["Game-Common-Server-ConfigCannotChange"] = new Dictionary<string, string>
		{
			["0"] = "option",
		},
			["Game-Common-Server-InvalidFaction"] = new Dictionary<string, string>
		{
			["0"] = "faction",
		},
			["Game-Common-Server-KickPlayer"] = new Dictionary<string, string>
		{
			["kickedPlayer"] = "player",
			["player"] = "admin",
		},
			["Game-Common-Server-KickedAnnouncement"] = new Dictionary<string, string>
		{
			["playerName"] = "player",
		},
			["Game-Common-Server-MalformedCommand"] = new Dictionary<string, string>
		{
			["0"] = "command",
		},
			["Game-Common-Server-MapChanged"] = new Dictionary<string, string>
		{
			["playerName"] = "player",
		},
			["Game-Common-Server-MoveToSpectators"] = new Dictionary<string, string>
		{
			["movedPlayer"] = "player",
			["player"] = "admin",
		},
			["Game-Common-Server-Rename"] = new Dictionary<string, string>
		{
			["newName"] = "name",
			["oldName"] = "player",
		},
			["Game-Server-ChangeAdmin"] = new Dictionary<string, string>
		{
			["playerName"] = "player",
		},
			["Game-Server-JoninGame"] = new Dictionary<string, string>
		{
			["playerName"] = "player",
		},
			["Game-Server-LeftLobby"] = new Dictionary<string, string>
		{
			["playerName"] = "player",
		},
			["Game-Server-ObserverDisconnected"] = new Dictionary<string, string>
		{
			["playerName"] = "player",
		},
			["Game-Server-PlayerDisconnected"] = new Dictionary<string, string>
		{
			["playerName"] = "player",
		},
			["Game-Server-PlayerTeamDisconnected"] = new Dictionary<string, string>
		{
			["playerName"] = "player",
			["teamNumber"] = "team",
		},
			["Game-Server-UnknownCommand"] = new Dictionary<string, string>
		{
			["0"] = "command",
		},
			["Game-Trait-LobbyOption-Message"] = new Dictionary<string, string>
		{
			["option"] = "value",
			["playerName"] = "player",
		},
		};

		static readonly Dictionary<string, string> LegacyIncomingKeys = new()
		{
			["notification-admin-change-configuration"] = "Game-Common-Server-HostOnlyConfig",
			["notification-admin-change-map"] = "Game-Common-Server-HostOnlyMap",
			["notification-admin-clear-spawn"] = "Game-Common-Server-HostOnlyCleanSpawn",
			["notification-admin-kick"] = "Game-Common-Server-HostOnlyKick",
			["notification-admin-kicked"] = "Game-Common-Server-KickPlayer",
			["notification-admin-lobby-info"] = "Game-Common-Server-HostOnlyLobbyInfo",
			["notification-admin-move-spectators"] = "Game-Common-Server-HostOnlyMoveToSpectators",
			["notification-admin-option"] = "Game-Common-Server-HostOnlyOption",
			["notification-admin-start-game"] = "Game-Common-Server-HostOnlyStart",
			["notification-admin-transfer-admin"] = "Game-Common-Server-HostOnlyMakeHost",
			["notification-blacklisted-server-name"] = "Game-Common-Server-Warning-Name",
			["notification-changed-map"] = "Game-Common-Server-MapChanged",
			["notification-chat-temp-disabled"] = "Game-PlayerMessageTracker-ChatTemporaryDisabled",
			["notification-connection-problems"] = "Game-Common-Server-ConnectProblem",
			["notification-custom-rules"] = "Game-Server-CustomRules",
			["notification-empty-slot"] = "Game-Common-Server-KickNoPlayerHere",
			["notification-error-game-started"] = "Game-Server-Handshake-GameAlreadyStarted",
			["notification-error-number-teams"] = "Game-Common-Server-CannotParseTeamNumber",
			["notification-game-full"] = "Game-Server-Handshake-GameFull",
			["notification-game-has-started"] = "Game-UnitOrders-GameStart",
			["notification-game-offline"] = "Game-Common-Server-GameOffline",
			["notification-game-paused"] = "Game-UnitOrders-Pause",
			["notification-game-saved"] = "Game-UnitOrders-GameSave",
			["notification-game-started"] = "Game-Server-GameStartedAnnouncement",
			["notification-game-unpaused"] = "Game-UnitOrders-Unpause",
			["notification-incompatible-mod"] = "Game-Server-Handshake-IncompatibleMod",
			["notification-incompatible-protocol"] = "Game-Server-Handshake-IncompatibleProtocol",
			["notification-incompatible-version"] = "Game-Server-Handshake-IncompatibleVersion",
			["notification-incorrect-password"] = "Game-Server-Handshake-IncorrectPassword",
			["notification-insufficient-enabled-spawn-points"] = "Game-Common-Server-MoreSlotNeeded",
			["notification-insufficient-votes-to-kick"] = "Game-VoteKickTracker-InsufficientVotes",
			["notification-invalid-bot-slot"] = "Game-Common-Server-CannotAddBotToPlayerSolt",
			["notification-invalid-bot-type"] = "Game-Common-Server-InvalidBot",
			["notification-invalid-configuration-command"] = "Game-Common-Server-InvalidConfigCommand",
			["notification-invalid-error-code"] = "Game-Common-Server-Warning-Error",
			["notification-invalid-faction-selected"] = "Game-Common-Server-InvalidFaction",
			["notification-invalid-lobby-info"] = "Game-Common-Server-InvalidLobbyInfo",
			["notification-joined"] = "Game-Server-JoninGame",
			["notification-kick-already-voted"] = "Game-VoteKickTracker-AlreadyVoted",
			["notification-kick-none"] = "Game-Common-Server-KickNoPlayerHere",
			["notification-kick-self"] = "Game-Common-Server-HostCannotKickSelf",
			["notification-kicked"] = "Game-Common-Server-KickedAnnouncement",
			["notification-lobby-disconnected"] = "Game-Server-LeftLobby",
			["notification-lobby-option"] = "Game-Common-Server-LobbySettingNotification",
			["notification-malformed-command"] = "Game-Common-Server-MalformedCommand",
			["notification-map-bots-disabled"] = "Game-Server-BotDisable",
			["notification-master-server-connected"] = "Game-Common-Server-MasterServerConnected",
			["notification-master-server-error"] = "Game-Common-Server-MasterServerDisconnected",
			["notification-move-spectators"] = "Game-Common-Server-MoveToSpectators",
			["notification-new-admin"] = "Game-Server-ChangeAdmin",
			["notification-nick-changed"] = "Game-Common-Server-Rename",
			["notification-no-kick-game-started"] = "Game-Common-Server-KickAfterStartRestricted",
			["notification-no-permission-to-join"] = "Game-Server-Handshake-NoPermission",
			["notification-no-port-forward"] = "Game-Common-Server-Warning-Port",
			["notification-no-start-until-required-slots-full"] = "Game-Common-Server-MorePlayerNeeded",
			["notification-no-start-without-players"] = "Game-Common-Server-NoPlayersToStart",
			["notification-observer-disconnected"] = "Game-Server-ObserverDisconnected",
			["notification-option-changed"] = "Game-Trait-LobbyOption-Message",
			["notification-option-locked"] = "Game-Common-Server-ConfigCannotChange",
			["notification-player-disconnected"] = "Game-Server-PlayerDisconnected",
			["notification-player-dropped"] = "Game-Common-Server-Timeout",
			["notification-requires-authentication"] = "Game-Server-Handshake-RequiresAuthentication",
			["notification-requires-host"] = "Game-Common-Server-HostOnly",
			["notification-requires-password"] = "Game-Server-Handshake-RequiresPassword",
			["notification-searching-map"] = "Game-Common-Server-SearchingMap",
			["notification-slot-closed"] = "Game-Common-Server-SlotClosedByHost",
			["notification-spawn-locked"] = "Game-Common-Server-SpawnLocked",
			["notification-spawn-occupied"] = "Game-Common-Server-SpawnPlayerHere",
			["notification-state-unchanged-game-started"] = "Game-Common-Server-CannotChangedStarted",
			["notification-state-unchanged-ready"] = "Game-Common-Server-CannotChangedMarkedReady",
			["notification-team-player-disconnected"] = "Game-Server-PlayerTeamDisconnected",
			["notification-temp-ban"] = "Game-Common-Server-BanPlayer",
			["notification-timeout-dropped"] = "Game-Common-Server-Timeout2",
			["notification-timeout-dropped-in"] = "Game-Common-Server-Timeout3",
			["notification-two-humans-required"] = "Game-Server-TwoMenReq",
			["notification-unable-to-start-a-vote"] = "Game-VoteKickTracker-UnableToStartVote",
			["notification-unknown-map"] = "Game-Common-Server-MapNotOnServer",
			["notification-unknown-server-command"] = "Game-Server-UnknownCommand",
			["notification-vote-kick-disabled"] = "Game-Common-Server-VoteKickDisabled",
			["notification-vote-kick-ended"] = "Game-VoteKickTracker-Ended",
			["notification-vote-kick-in-progress"] = "Game-VoteKickTracker-InProgress",
			["notification-vote-kick-started"] = "Game-VoteKickTracker-Started",
			["notification-you-were-banned"] = "Game-Server-Handshake-Banned",
			["notification-you-were-kicked"] = "Game-Server-YouWereKicked",
			["notification-you-were-temp-banned"] = "Game-Server-Handshake-TempBanned",
		};

		static readonly Dictionary<string, Dictionary<string, string>> LegacyIncomingArguments = new()
		{
			["notification-admin-kicked"] = new Dictionary<string, string>
		{
			["admin"] = "player",
			["player"] = "kickedPlayer",
		},
			["notification-changed-map"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
		},
			["notification-error-number-teams"] = new Dictionary<string, string>
		{
			["raw"] = "0",
		},
			["notification-invalid-faction-selected"] = new Dictionary<string, string>
		{
			["faction"] = "0",
		},
			["notification-joined"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
		},
			["notification-kicked"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
		},
			["notification-lobby-disconnected"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
		},
			["notification-malformed-command"] = new Dictionary<string, string>
		{
			["command"] = "0",
		},
			["notification-move-spectators"] = new Dictionary<string, string>
		{
			["admin"] = "player",
			["player"] = "movedPlayer",
		},
			["notification-new-admin"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
		},
			["notification-nick-changed"] = new Dictionary<string, string>
		{
			["name"] = "newName",
			["player"] = "oldName",
		},
			["notification-observer-disconnected"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
		},
			["notification-option-changed"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
			["value"] = "option",
		},
			["notification-option-locked"] = new Dictionary<string, string>
		{
			["option"] = "0",
		},
			["notification-player-disconnected"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
		},
			["notification-state-unchanged-game-started"] = new Dictionary<string, string>
		{
			["command"] = "0",
		},
			["notification-team-player-disconnected"] = new Dictionary<string, string>
		{
			["player"] = "playerName",
			["team"] = "teamNumber",
		},
			["notification-temp-ban"] = new Dictionary<string, string>
		{
			["admin"] = "player",
			["player"] = "bannedPlayer",
		},
			["notification-unknown-server-command"] = new Dictionary<string, string>
		{
			["command"] = "0",
		},
		};

		static bool Spoofed => Game.Settings?.Player?.SpoofMultiplayerVersion == true;

		public static string MapOutgoingKey(string key)
		{
			if (!Spoofed || string.IsNullOrEmpty(key))
				return key;

			return LegacyKeys.TryGetValue(key, out var legacyKey) ? legacyKey : key;
		}

		public static object[] MapOutgoingArgs(string key, object[] args)
		{
			if (!Spoofed || args == null || !LegacyArguments.TryGetValue(key, out var map))
				return args;

			var mapped = (object[])args.Clone();
			for (var i = 0; i + 1 < mapped.Length; i += 2)
			{
				if (mapped[i] is string name && map.TryGetValue(name, out var legacyName))
					mapped[i] = legacyName;
			}

			return mapped;
		}

		public static string MapIncomingKey(string key)
		{
			if (string.IsNullOrEmpty(key))
				return key;

			return LegacyIncomingKeys.TryGetValue(key, out var currentKey) ? currentKey : key;
		}

		public static object[] MapIncomingArgs(string key, object[] args)
		{
			if (args == null || !LegacyIncomingArguments.TryGetValue(key, out var map))
				return args;

			var mapped = (object[])args.Clone();
			for (var i = 0; i + 1 < mapped.Length; i += 2)
			{
				if (mapped[i] is string name && map.TryGetValue(name, out var currentName))
					mapped[i] = currentName;
			}

			return mapped;
		}
	}
}
