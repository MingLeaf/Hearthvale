#!/usr/bin/env python3
"""Deterministic MCP client for Hearthvale's Unity Editor bridge."""

from __future__ import annotations

import argparse
import asyncio
import json
from datetime import timedelta
from typing import Any

from mcp import ClientSession
from mcp.client.streamable_http import streamable_http_client


def dump(value: Any) -> str:
    if hasattr(value, "model_dump"):
        value = value.model_dump(mode="json", by_alias=True)
    return json.dumps(value, ensure_ascii=False, indent=2)


async def run(args: argparse.Namespace) -> int:
    async with streamable_http_client(args.url) as (read_stream, write_stream, _):
        async with ClientSession(read_stream, write_stream) as session:
            initialized = await session.initialize()

            if args.command == "init":
                print(dump(initialized))
                return 0

            if args.command == "tools":
                print(dump(await session.list_tools()))
                return 0

            if args.command == "resources":
                print(dump(await session.list_resources()))
                return 0

            if args.command == "read":
                print(dump(await session.read_resource(args.uri)))
                return 0

            if args.command == "call":
                payload = json.loads(args.arguments) if args.arguments else {}
                result = await session.call_tool(
                    args.tool,
                    payload,
                    read_timeout_seconds=timedelta(seconds=args.timeout),
                )
                print(dump(result))
                return 1 if result.isError else 0

            if args.command == "verify":
                tools = await session.list_tools()
                resources = await session.list_resources()
                print(json.dumps({
                    "server": initialized.serverInfo.model_dump(mode="json"),
                    "protocolVersion": initialized.protocolVersion,
                    "toolCount": len(tools.tools),
                    "resourceCount": len(resources.resources),
                    "tools": [tool.name for tool in tools.tools],
                    "resources": [str(resource.uri) for resource in resources.resources],
                }, ensure_ascii=False, indent=2))
                return 0

    return 2


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--url", default="http://127.0.0.1:8080/mcp")
    parser.add_argument("--timeout", type=float, default=300.0)
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("init")
    sub.add_parser("tools")
    sub.add_parser("resources")
    sub.add_parser("verify")
    read = sub.add_parser("read")
    read.add_argument("uri")
    call = sub.add_parser("call")
    call.add_argument("tool")
    call.add_argument("arguments", nargs="?", default="{}")
    args = parser.parse_args()
    raise SystemExit(asyncio.run(run(args)))


if __name__ == "__main__":
    main()
