from playwright.sync_api import sync_playwright
from pathlib import Path
import fitz
with sync_playwright() as p:
 b=p.chromium.launch(executable_path='/usr/bin/chromium',args=['--no-sandbox'])
 t=b.new_page()
 t.set_default_timeout(2000)
 t.on("pageerror",lambda e: print("ERROR",e))
 t.goto(Path("index.html").resolve().as_uri())
 def put(k,v):t.fill('[data-k='+k+']',v)
 put('name','Nova & Co')
 t.click('text=Save profile')
 put('name','Ajay')
 put('title','Laptop')
 put('rate','118')
 put('tax','18')
 t.select_option('[data-k=mode]','Inclusive')
 assert t.evaluate('calc().base')==10000
 t.select_option('[data-k=mode]','Exclusive')
 assert t.evaluate('calc().total')==13924
 t.click('text=Save invoice')
 t.wait_for_selector('#sheet')
 t.evaluate('window.print=()=>{}')
 for size in ['A4','A5','Letter','80mm','58mm']:
  t.select_option('#size',size)
  t.evaluate('printBill()')
  t.evaluate("document.body.append(document.querySelector('#sheet'))")
  pdf=fitz.open(stream=t.pdf(prefer_css_page_size=True),filetype='pdf')
  print(size,len(pdf),pdf[0].rect)
  assert len(pdf)==1 and 'Laptop' in pdf[0].get_text()
  t.evaluate("document.querySelector('#sheet').remove();openBill(db.bills[0])")
 t.reload()
 assert t.evaluate('doc.no')==102
 t.evaluate('backupView()')
 print('ok')
