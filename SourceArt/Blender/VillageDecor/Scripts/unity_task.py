import asyncio, json, sys
from pathlib import Path
from fastmcp import Client

async def main():
    request=json.loads(Path(sys.argv[1]).read_text(encoding='utf-8-sig'))
    async with Client('http://127.0.0.1:8080/mcp',timeout=90) as client:
        selected=await client.call_tool('set_active_instance',{'instance':'forest@88d9c3bf535d4dda'})
        if selected.is_error:raise RuntimeError(str(selected))
        if 'schemas' in request:
            for tool in await client.list_tools():
                if tool.name in request['schemas']:print(tool.name,json.dumps(tool.inputSchema))
            return
        if 'code_file' in request:
            request['arguments']['code']=Path(request['code_file']).read_text(encoding='utf-8-sig')
        result=await client.call_tool(request['tool'],request.get('arguments',{}))
        print(json.dumps(result.structured_content or result.data or [c.text for c in result.content if hasattr(c,'text')],ensure_ascii=True))

asyncio.run(main())
