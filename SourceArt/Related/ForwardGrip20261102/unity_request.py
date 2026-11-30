import asyncio
import json
import sys
from pathlib import Path
from fastmcp import Client

async def main():
    async with Client('http://127.0.0.1:8080/mcp', timeout=120) as client:
        mode, value = sys.argv[1:3]
        if mode == 'resource':
            result = await client.read_resource(value)
            for item in result:
                print(item.text)
        elif mode == 'schema':
            for tool in await client.list_tools():
                if tool.name in value.split(','):
                    print(tool.name, json.dumps(tool.inputSchema))
        else:
            request = {'tool': 'execute_code', 'arguments': {'action': 'execute', 'code': Path(value).read_text(encoding='utf-8-sig')}} if mode == 'code' else json.loads(Path(value).read_text(encoding='utf-8-sig'))
            result = await client.call_tool(request['tool'], request.get('arguments', {}))
            for item in result.content:
                if hasattr(item, 'text'):
                    print(item.text)

if __name__ == '__main__':
    assert len(sys.argv) == 3
    asyncio.run(main())
