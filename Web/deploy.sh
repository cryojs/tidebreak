#!/bin/bash
# Builds the website and puts it online with Vercel. The first time, it asks you to log in and name the project.
set -euo pipefail
cd "$(dirname "$0")"
./build.sh
npx --yes vercel@latest deploy --prod dist/tidebreak
