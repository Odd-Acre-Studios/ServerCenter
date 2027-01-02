# ServerCenter handoff

What this app does for Matt today, and what depends on it, so that its replacement (ServerCentr) can take over without losing anything.

Written 2027-01-01 from the code at `4819e6f`, version 0.1.25. Nobody connected to the server for this. Each fact is one of three kinds:

- **No mark:** read in the code of this repo.
- **(docs)**: only this repo's own notes say so, mostly `workplan.md` from July 2026.
- **(guess)**: neither. Matt's answers are at the end.

The code says what the app *can* do. What is installed and used at home is only known from the notes, or not at all.

## In short

- It shows whether each computer in the rack is up, and how busy it is.
- From a Windows app it restarts services, installs updates (Ubuntu packages, Plex, SteamCMD), and starts, stops and restarts virtual machines.
- It can install and configure game servers. Only Counter-Strike 2 is built in, and that was never tried on real hardware (docs).
- It updates itself everywhere, every 5 minutes, without asking.
- **It does nothing on a schedule for the servers.** Every update, restart or VM action starts with a click or a call to its API.
- **It backs up nothing.** Its own database has no backup either.
- So if it stopped today, the virtual machines, Plex and the games would keep running. Matt would lose the overview and the buttons. That is as far as the code shows, and Matt says nothing else calls it (2027-01-02).

## What runs where

| Part | Where | What is on that computer |
| --- | --- | --- |
| Controller | Docker container `servercenter-controller` on the hypervisor | `/opt/servercenter-controller/docker-compose.yml` and `templates/`; volume `controller-data` with `/data/servercenter.db`; the timer `servercenter-controller-update.timer` |
| Agent | The hypervisor itself and each virtual machine, the same program, as root | `/opt/servercenter-agent`; settings in `/etc/servercenter-agent/agent.env`; certificate, if used, in `/var/lib/servercenter-agent/identity`; service `servercenter-agent`; timer `servercenter-agent-update.timer` |
| Windows app | Matt's PC, installed with Velopack as `ServerCenter` | `%APPDATA%\ServerCenter\settings.json`: controller address, window place and size, last tab |

- The hypervisor and 4 guests are in use: plex, satisfactory, web and torrent (docs, 2026-07-11).
- The controller listens on port 5080 without encryption. That is what the installer sets up. A version with certificates on port 5443 is built but not the default, and the agents' self-update doesn't work with it.
- Agents call the controller, never the other way round. The Windows app only talks to the controller.
- The controller reaches the virtual machines through the hypervisor's libvirt socket, with `virsh`.
- The hypervisor is called `host`. Each guest is called by its hostname.

## What it does for Matt

### Overview (Fleet tab)
One card per computer, refreshed every 2 seconds:
- Agent: Online, Stale (nothing heard for 30 s) or Offline (90 s).
- Virtual machine: Running, Stopped or Unknown. A paused one shows as Stopped. This is separate from the agent, so the two can disagree.
- Last seen, agent version, operating system, CPU, memory, system disk, and a mark when Ubuntu wants a restart.

A guest is matched to its virtual machine by name, every 30 seconds. The link can be set by hand through the API.

### Actions on a card
- **Restart a service**, chosen from the services found on that computer.
- **Update**, with one of the update policies:
  - `apt`: Ubuntu package updates (`apt-get upgrade`, so not the ones that need other packages added or removed).
  - `plex`: stop Plex, install the newest version from plex.tv, start it. Skipped where Plex isn't installed. Only the 64-bit Intel/AMD build.
  - `steamcmd`: update the SteamCMD tool itself. Skipped where it isn't there.
- **Start, stop, restart the virtual machine** (guests only). Stop asks the guest to shut down; it doesn't pull the plug.

### Game servers (Servers tab)
- Add a server to a computer, install it, write its config file from a template, read and edit that file by hand, run the whole recipe, remove it.
- A recipe does, in order: packages, SteamCMD download, config files, scripts, systemd service.
- Counter-Strike 2 (`cs2`) is the only game built in: Steam app 730, in `/opt/servercenter/cs2/<name>`, service `sc-cs2-<name>.service`, config `game/csgo/cfg/gameserver.cfg`. Several can run on one computer.
- Other games can be added as JSON, without changing code.

### Everything else
- Jobs tab: the last 50 actions and how they ended.
- Settings tab: controller address, an editor for update policies, one-time tokens for adding a computer with certificates.
- The Windows app looks for its own update 5 seconds after start and every 5 minutes, and shows a bar with Install or Later.

## What it does by itself

| When | What |
| --- | --- |
| Every 5 minutes, hypervisor | `docker compose pull` and `up -d`: the controller moves to the newest `:latest` image |
| Every 5 minutes, each computer | The agent asks the controller for its version. If it differs, newer or older, it is replaced and restarted. There is no way back built in |
| Every 10 seconds | Each agent reports in |
| Every 5 seconds | The controller asks `virsh` for the state of the machines |
| Every start of the controller | The policies `apt`, `plex`, `steamcmd` and the game `cs2` are added if missing. Changed ones are left alone |

So one release reaches everything: GitHub, then the controller, then every agent, with no click in between.

## What depends on it

- **Matt**, for the overview and the buttons above.
- **The agents** on every computer depend on the controller for their work and their updates.
- **Game servers made with it** are ordinary systemd services. They keep running without it, but their settings, passwords included, are in its database.
- **No other project in `E:\code` uses it.** Some mention it in notes. Searched 2027-01-01.
- Scripts, bookmarks or dashboards elsewhere that call its API (guess: none).

## What it depends on

GitHub (releases for the agent installer and the Windows app), GitHub's image store (the controller), plex.tv, Steam without an account, Ubuntu's package servers, Docker and libvirt on the hypervisor.

The repo moved to `Odd-Acre-Studios/ServerCenter` on 2027-01-01. What that means:
- **Windows app:** 0.1.25 still asks the old address. GitHub forwards it (tested over the web, not with an installed app).
- **Controller:** image names are not forwarded. The server's own compose file names `ghcr.io/matthewjenner/servercenter-controller`, which gets no more updates. **Everything stays at 0.1.25** until the new image exists and is public, and that one line on the server is changed to `ghcr.io/odd-acre-studios/servercenter-controller:latest`.

## The data to take along

All of it is on the controller, in `/data/servercenter.db` (SQLite):

| Table | What | For the replacement |
| --- | --- | --- |
| `node` | The computers, and which virtual machine each one is | Take |
| `server_instance` | Game servers and their settings. **Has passwords and Steam tokens in plain text** | Take, as a secret |
| `update_policy`, `game_descriptor`, `build_recipe` | The definitions, every version | Take the ones Matt made or changed; the built-in ones are in `DefaultPolicies.cs` and `DefaultGames.cs` |
| `job`, `job_log` | What was done and its output. **Can have passwords too:** job settings, and any config file that was opened in the editor | Keep only if Matt wants the history |
| `agent_identity`, `controller_ca`, `bootstrap_token` | Who may connect. **Has the private key in plain text** | Make new ones |

Also take:
- `/opt/servercenter-controller/templates/`: config templates. They are in no repo. The installer leaves the folder empty.
- `/etc/servercenter-agent/agent.env` on each computer, for its name and kind.
- On the PC, only the controller address.

**How to copy the database:** the command in the runbook used `sqlite3`, which the image doesn't install. Turn off its update timer, which would start it again, stop the controller, copy the whole `/data` folder, and start both again:

```
sudo systemctl stop servercenter-controller-update.timer
docker stop servercenter-controller
docker cp servercenter-controller:/data ./servercenter-data
docker start servercenter-controller
sudo systemctl start servercenter-controller-update.timer
```

Not tried. Treat the copy as a secret, and open it once before trusting it.

## What looks built but isn't

The replacement shouldn't promise these as "already there".

**Not connected to anything**
- Update windows: a policy can have one, but nothing starts an update when it opens.
- Restart after an update: it is only noted, never done.
- Backups to S3, backups of saves, player counts, telling players before a shutdown, and checking that a game really answers: the parts exist, nothing uses them.
- Turning off Ubuntu's own automatic updates: written, never called. So they may still be on (guess).
- Warnings or snapshots before an update: only "notify" exists. A policy that asks for a snapshot, draining or quiescing fails.
- Renewing or withdrawing an agent's certificate. Windows agents.
- Canceling a job, and time limits: nothing sets either.

**Goes wrong**
- A job for a computer that is offline waits. When the computer comes back, the job is marked failed, or put back in the queue and never sent.
- If the connection drops during a job, the job stays "running" for good, though the command on the computer goes on. A self-update of the agent in the middle of a job loses the job.
- If the first `virsh` call after a start fails, machine states stay Unknown until the controller is restarted.
- Writing the CS2 config fails unless `templates/cs2/gameserver.cfg` was put there by hand. SteamCMD also has to be installed first; the recipe doesn't do it.
- A computer, policy, game or recipe can't be deleted.

**Not safe outside a trusted network**
- Without certificates there is no login. Anyone on the home network can run jobs as root on every computer, and read the passwords through the API.
- Game servers it sets up run as root, with their passwords in the service's start line.

## Taking over, in order

1. Read Matt's answers below; they decide what is rebuilt.
2. Copy the `agent.env` files. The database only as a safety copy: nothing in it has to move, and there are no templates.
3. Build the replacement for what Matt uses: the overview, service restart, the `apt` and `plex` updates, whether SteamCMD is there and up to date, and start/stop/restart of machines, also on the computers that run games. Not the automatic setup of game servers.
4. Run both side by side on one computer. They don't get in each other's way if the replacement uses other names, folders and ports. Never let both update the same computer at the same time: `apt` locks.
5. Move the computers over one at a time. On each: turn off `servercenter-agent-update.timer` first, then `servercenter-agent`.
6. Last, on the hypervisor: turn off `servercenter-controller-update.timer`, then stop the container. Keep the `controller-data` volume until the replacement has proven itself. `docker compose down -v` deletes it.
7. Services named `sc-*` are game servers, not parts of this app. Leave them running.
8. Uninstall the Windows app. Then archive the repo; a release from it would otherwise still reach every computer that wasn't moved.

`linux-smoke-runbook.md` has the full removal commands.

## Interfaces, for reference

**HTTP** (port 5080)
- `POST /jobs/service-restart`, `update-apply`, `server-install`, `server-config-apply`, `server-config-read`, `server-config-write`, `recipe-apply`; `GET /jobs/{id}/logs`
- `GET` and `POST /update-policies`, `/game-descriptors`, `/build-recipes`, `/server-instances`; `DELETE /server-instances/{id}`
- `GET /nodes/{id}/services`, `/nodes/{id}/server-instances`, `/server-instances/{id}/config-files`, `/libvirt-domains`
- `POST /nodes/provision`, `/nodes/{id}/libvirt-domain`, `/enroll-token`, `/enroll`
- `GET /agent/version`, `/agent/bundle/{rid}`, `/`

**gRPC** (`/Contracts`): `AgentLink` for the agents; `FleetView` and `JobView` for the Windows app.

**Job types:** `service.restart`, `update.apply`, `server.install`, `server.config-apply`, `server.config-read`, `server.config-write`, `server.remove`, `recipe.apply`, `vm.start`, `vm.stop`, `vm.restart`.

## State of this repo

- Done 2027-01-01: new repo address and image name, a release check that stops when GitHub gives no clear answer, one CI run per branch at a time, a search for secrets before each commit and in CI.
- Not released. The version is still 0.1.25, which is already out, so a push publishes nothing.
- Open items are in `workplan.md` under "Open items". Matt decided: no new features here, and no move to the app template.

## Matt's answers (2027-01-02)

These go before anything above that says otherwise.

1. **Computers:** the hypervisor and 4 virtual machines, and all of them are in the app.
2. **Buttons:** Matt uses all of them: the overview, service restart, updates, Plex, and start/stop/restart of machines. Updating Plex and running updates is what
   Matt does most, so those come first.
3. **Game servers: Matt runs some, and they stay.** Their computers are in the app like any other: overview, restarting a game's service, updates, and
   start/stop/restart of the machine must all work for them. **Only the automatic setup of game servers is left out**, which is what the Servers tab was for:
   installing them, recipes, game definitions, config files and templates. Matt never used it, because it never worked well; a script was easier. Other
   things may be added later.
4. **Own policies, games, recipes, templates:** none. The built-in `apt` and `plex` policies are enough to start with.
5. **Certificates:** Matt doesn't believe there are any. Not checked on the server.
6. **Ubuntu's own automatic updates:** Matt believes they are still on. Not checked. So the remake has to cope with `apt` being locked by them.
7. **Anything else that calls it:** nothing.
8. **Database:** Matt doesn't remember which one it uses (SQLite, one file), so assume there is no copy.
9. **The example address in the Settings tab:** not real. Nothing private is in the history because of it.

**Later, not in the first version:** updating Matt's Mac server, the one for gen AI and game tuning. Don't build it now, but don't assume that every computer
is Ubuntu or a virtual machine.

**What follows from this (Claude's reading, not Matt's words):**
- No data has to move. Nothing in the database was made by hand, and the computers register themselves. The job history starts empty.
- **SteamCMD: a status, no update button** (Matt, 2027-01-02). Each computer shows whether SteamCMD is installed and whether it is out of date. It updates itself
  every time it runs, so an old one is a sign of trouble.
  - Possible, though the old code says it has no version to compare: Valve publishes the newest one at `https://media.steampowered.com/client/steam_cmd_linux`
    (`"version"`, read 2027-01-02). The installed one should be in SteamCMD's own `package` folder (guess, check it on a real server).
  - An old one can also just mean that it hasn't run since Valve's last release. So show when it last ran too: old **after** a run is the real warning.
- Today anybody on the home network can run things as root through this app, because it has no login. The remake needs one from its first version.
