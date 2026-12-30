# MiniErp public web demo

This Linux x64 package includes the MiniErp web app, .NET runtime, browser
assets and a SQLite snapshot for this release. Use Ubuntu 26.04 x64 with
Caddy, systemd, Bash, GNU core utilities, util-linux (`flock`), curl and
sqlite3. Use the packaged snapshot with the binaries from the same
verified archive.

## Prepare and install

Run `sha256sum -c SHA256SUMS` in the directory containing the archive,
manifest and checksum file. Extract the archive in a review directory to
inspect these deployment files. The archive and its checksums must come
from a trusted build source.

From the extracted `deployment` directory, create the service user and
install the service configuration once.

```bash
sudo adduser --system --group --no-create-home minierp-demo
sudo install -d -m 0755 /etc/tripous
sudo install -m 0600 minierp.env.example /etc/tripous/minierp.env
sudo install -m 0755 manage.sh /usr/local/sbin/minierp-public-demo
sudo install -m 0644 minierp-public-demo.service minierp-public-demo-reset.service \
    minierp-public-demo-reset.timer /etc/systemd/system/
sudo systemctl daemon-reload
```

Check the values in `/etc/tripous/minierp.env`. The app uses Production
and listens at `127.0.0.1:7420`. Keep that port closed at the firewall.
Review the `Caddyfile.example` site block for `erp.tripous.dev` before
adding it to Caddy. Caddy should terminate HTTPS and supply the
forwarded protocol and client address. MiniErp accepts those headers
from one hop at IPv4 loopback. Keep the environment file outside the release.
When changing the local port, adjust Caddy and set `MINIERP_HEALTH_URL`
for both manual lifecycle commands and the reset service.

For an existing installation that uses the old version format, reinstall the
updated `manage.sh` as shown above before deploying a `7.YY.MMDD.N` release.

Pass the directory containing the archive, its manifest and checksum file
to the deploy command. Replace the example path and version with the
actual values.

```bash
sudo /usr/local/sbin/minierp-public-demo deploy /path/to/verified/MiniErp 7.26.1230.1
sudo systemctl enable minierp-public-demo.service
sudo systemctl enable --now minierp-public-demo-reset.timer
curl --fail --silent --show-error --output /dev/null https://erp.tripous.dev/
```

The account is `demo` / `tripous`. Reference and setup forms are read-only for the demo account. Sales and purchase documents can be entered, posted and reversed using the normal document actions. The login page displays these public
credentials and describes the shared data policy.

## Update, roll back and reset

Run the same deploy command with the new release directory and version.
Deployment checks package and snapshot integrity and activates a fresh
copy of the new release's snapshot. Use rollback to reactivate the
previous binaries and their database together.

```bash
sudo /usr/local/sbin/minierp-public-demo rollback
sudo systemctl start minierp-public-demo-reset.service
systemctl list-timers minierp-public-demo-reset.timer
journalctl -u minierp-public-demo.service -u minierp-public-demo-reset.service
```

The default schedule is **04:00 Europe/Athens**. To override it, use
`systemctl edit minierp-public-demo-reset.timer`. Add an empty
`OnCalendar=` before the new `OnCalendar=` value and restart the timer.
Use `systemd-analyze calendar '*-*-* 04:00:00 Europe/Athens'` to check the
next run time.

Deployment, rollback and reset share an exclusive lifecycle lock.
Each operation stops the application and checks that its main process
has exited before switching the active generation. SQLite and any
WAL/SHM sidecars stay together in their original generation until the
new one passes the local readiness check. On failure the original
generation is restored and restarted. If recovery cannot stop the
service safely, it retains both generations and reports the failure.
The service uses process-local cookie keys, so a restart invalidates
old browser sessions.

Application files and immutable snapshots live under
`/opt/tripous/minierp/releases`. Live SQLite data lives under
`/var/lib/tripous/minierp/generations`. The application writes only into
its active data directory. The lifecycle script manages the generation
pointers. Keep logs in the systemd journal. Older immutable release
directories remain available for inspection.
