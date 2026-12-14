#!/usr/bin/env bash
# Run as root: sudo scripts/linux/configure-firewall.sh
# Opens Vision's phone protocol ports: TCP 5000 (frames) and UDP 5001 (discovery).
set -euo pipefail

if [[ ${EUID:-$(id -u)} -ne 0 ]]; then
    echo "Run this script as root: sudo $0" >&2
    exit 1
fi

if command -v ufw >/dev/null 2>&1 && ufw status 2>/dev/null | grep -qi 'Status: active'; then
    ufw allow 5000/tcp comment 'Vision phone frames'
    ufw allow 5001/udp comment 'Vision discovery'
    ufw status
elif command -v firewall-cmd >/dev/null 2>&1 && firewall-cmd --state >/dev/null 2>&1; then
    firewall-cmd --permanent --add-port=5000/tcp
    firewall-cmd --permanent --add-port=5001/udp
    firewall-cmd --reload
    firewall-cmd --list-ports
else
    echo "No active ufw or firewalld detected. Open these ports in your firewall manually:"
    echo "  TCP 5000 inbound (phone frames)"
    echo "  UDP 5001 inbound (phone discovery)"
    exit 0
fi
