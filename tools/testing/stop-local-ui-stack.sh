#!/usr/bin/env bash
set -euo pipefail

pkill -f 'module/admin/E.ABP.Modules.Admin.Web/E.ABP.Modules.Admin.Web.csproj' || true
pkill -f 'module/cms/E.ABP.Modules.Cms.Web/E.ABP.Modules.Cms.Web.csproj' || true
pkill -f 'module/cms-site/E.ABP.Modules.Cms.Site.Web/E.ABP.Modules.Cms.Site.Web.csproj' || true
pkill -f 'module/gateway/E.ABP.Modules.Gateway.Web/E.ABP.Modules.Gateway.Web.csproj' || true
pkill -f 'vite --host 127.0.0.1 --port 3010' || true

echo 'local ui stack stop signal sent'
