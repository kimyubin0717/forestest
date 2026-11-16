import asyncio,json,sys
from pathlib import Path
from fastmcp import Client
async def main():
 request=json.loads(Path(sys.argv[1]).read_text(encoding='utf-8-sig'))
 async with Client('http://127.0.0.1:8080/mcp',timeout=90) as client:
  result=await client.call_tool(request['tool'],request.get('arguments',{}))
  data=json.loads(next(c.text for c in result.content if hasattr(c,'text')))
  output=Path(sys.argv[2]);output.parent.mkdir(parents=True,exist_ok=True);output.write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
  info=data.get('data') if isinstance(data.get('data'),dict) else {}
  details=info.get('result') if isinstance(info.get('result'),dict) else {}
  print(json.dumps({'success':data.get('success'),'message':data.get('message'),'job':info.get('job_id'),'status':info.get('status'),'summary':details.get('summary'),'error':data.get('error')},ensure_ascii=True))
asyncio.run(main())
