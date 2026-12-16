#!/usr/bin/env python3
"""Product illustrations (SVG) generate karta hai -> ShopEase/wwwroot/images/products/"""
import os

OUT = os.path.join(os.path.dirname(__file__), "..", "ShopEase", "wwwroot", "images", "products")
os.makedirs(OUT, exist_ok=True)

def wrap(bg1, bg2, body, shadow=True):
    sh = '<ellipse cx="300" cy="522" rx="170" ry="16" fill="#000" opacity=".12"/>' if shadow else ''
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 600 600" width="600" height="600">
<defs>
<linearGradient id="bg" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="{bg1}"/><stop offset="1" stop-color="{bg2}"/></linearGradient>
<linearGradient id="scr" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#2dd4bf"/><stop offset="1" stop-color="#6366f1"/></linearGradient>
<linearGradient id="shine" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#fff" stop-opacity=".35"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>
</defs>
<rect width="600" height="600" fill="url(#bg)"/>
<circle cx="480" cy="110" r="150" fill="#fff" opacity=".35"/>
<circle cx="90" cy="520" r="110" fill="#fff" opacity=".25"/>
{sh}
{body}
</svg>'''

P = {}

P["phone"] = wrap("#dbeafe", "#bfdbfe", '''
<rect x="205" y="85" width="190" height="410" rx="36" fill="#0f172a"/>
<rect x="217" y="100" width="166" height="380" rx="26" fill="url(#scr)"/>
<rect x="268" y="108" width="64" height="14" rx="7" fill="#0f172a"/>
<g fill="#fff" opacity=".9"><rect x="235" y="150" width="46" height="46" rx="12"/><rect x="291" y="150" width="46" height="46" rx="12" opacity=".7"/><rect x="235" y="206" width="46" height="46" rx="12" opacity=".7"/><rect x="291" y="206" width="46" height="46" rx="12"/></g>
<rect x="235" y="380" width="130" height="14" rx="7" fill="#fff" opacity=".8"/><rect x="235" y="406" width="90" height="10" rx="5" fill="#fff" opacity=".5"/>
<rect x="217" y="100" width="70" height="380" rx="26" fill="url(#shine)"/>
''')

P["laptop"] = wrap("#e0e7ff", "#c7d2fe", '''
<rect x="125" y="140" width="350" height="240" rx="16" fill="#1e293b"/>
<rect x="140" y="155" width="320" height="210" rx="8" fill="url(#scr)"/>
<path d="M140 330 L250 235 L320 300 L380 250 L460 330 L460 365 L140 365Z" fill="#0f172a" opacity=".25"/>
<circle cx="400" cy="200" r="18" fill="#fff" opacity=".8"/>
<path d="M85 385 H515 L490 412 Q486 418 478 418 H122 Q114 418 110 412Z" fill="#cbd5e1"/>
<rect x="260" y="385" width="80" height="8" rx="4" fill="#94a3b8"/>
<rect x="140" y="155" width="130" height="210" rx="8" fill="url(#shine)"/>
''')

P["headphones"] = wrap("#fce7f3", "#fbcfe8", '''
<path d="M165 340 C165 130 435 130 435 340" fill="none" stroke="#1f2937" stroke-width="26" stroke-linecap="round"/>
<path d="M165 340 C165 150 435 150 435 340" fill="none" stroke="#6b7280" stroke-width="6" stroke-linecap="round" opacity=".5"/>
<rect x="125" y="300" width="80" height="150" rx="38" fill="#111827"/>
<rect x="395" y="300" width="80" height="150" rx="38" fill="#111827"/>
<rect x="190" y="318" width="28" height="114" rx="14" fill="#ec4899"/>
<rect x="382" y="318" width="28" height="114" rx="14" fill="#ec4899"/>
<rect x="138" y="330" width="26" height="90" rx="13" fill="#374151"/>
<rect x="436" y="330" width="26" height="90" rx="13" fill="#374151"/>
''')

P["watch"] = wrap("#dcfce7", "#bbf7d0", '''
<rect x="245" y="60" width="110" height="150" rx="20" fill="#1f2937"/>
<rect x="245" y="390" width="110" height="150" rx="20" fill="#1f2937"/>
<rect x="198" y="185" width="204" height="230" rx="56" fill="#0f172a"/>
<rect x="210" y="197" width="180" height="206" rx="46" fill="url(#scr)"/>
<rect x="402" y="265" width="14" height="48" rx="6" fill="#475569"/>
<circle cx="300" cy="300" r="62" fill="#0f172a" opacity=".3"/>
<g stroke="#fff" stroke-width="8" stroke-linecap="round"><line x1="300" y1="300" x2="300" y2="256"/><line x1="300" y1="300" x2="332" y2="318"/></g>
<circle cx="300" cy="300" r="7" fill="#fff"/>
<g fill="#fff" opacity=".8"><circle cx="300" cy="226" r="4"/><circle cx="300" cy="374" r="4"/><circle cx="226" cy="300" r="4"/><circle cx="374" cy="300" r="4"/></g>
''')

P["speaker"] = wrap("#ffedd5", "#fed7aa", '''
<rect x="170" y="130" width="260" height="360" rx="54" fill="#1f2937"/>
<rect x="170" y="130" width="100" height="360" rx="54" fill="url(#shine)"/>
<circle cx="300" cy="230" r="46" fill="#111827"/><circle cx="300" cy="230" r="28" fill="#374151"/><circle cx="300" cy="230" r="10" fill="#6b7280"/>
<circle cx="300" cy="366" r="80" fill="#111827"/><circle cx="300" cy="366" r="62" fill="#374151"/><circle cx="300" cy="366" r="26" fill="#111827"/><circle cx="300" cy="366" r="12" fill="#6b7280"/>
<circle cx="300" cy="162" r="6" fill="#f97316"/>
''')

P["jacket"] = wrap("#dbeafe", "#93c5fd", '''
<path d="M215 110 L130 150 L88 340 L150 358 L178 250 L178 490 L422 490 L422 250 L450 358 L512 340 L470 150 L385 110 L335 150 H265Z" fill="#3b6ea5"/>
<path d="M215 110 L265 150 L300 205 L335 150 L385 110 L335 105 L300 150 L265 105Z" fill="#2f5a8a"/>
<line x1="300" y1="205" x2="300" y2="490" stroke="#1e3a5f" stroke-width="5"/>
<rect x="205" y="300" width="70" height="62" rx="6" fill="none" stroke="#1e3a5f" stroke-width="4" stroke-dasharray="8 6"/>
<rect x="325" y="300" width="70" height="62" rx="6" fill="none" stroke="#1e3a5f" stroke-width="4" stroke-dasharray="8 6"/>
<g fill="#e2e8f0"><circle cx="300" cy="235" r="7"/><circle cx="300" cy="295" r="7"/><circle cx="300" cy="355" r="7"/><circle cx="300" cy="415" r="7"/></g>
<path d="M178 250 L178 490 L230 490 L230 250Z" fill="#fff" opacity=".08"/>
''')

P["sneaker"] = wrap("#fee2e2", "#fecaca", '''
<path d="M95 405 V318 Q95 292 122 288 L235 268 Q285 258 308 205 L342 214 Q352 268 402 290 L478 312 Q512 322 512 358 V405Z" fill="#ef4444"/>
<path d="M308 205 L342 214 Q350 250 372 270 L300 280 Q285 250 308 205Z" fill="#b91c1c" opacity=".5"/>
<path d="M95 360 H512 V405 H95Z" fill="#fff"/>
<path d="M85 405 H520 Q528 405 526 418 Q520 440 490 440 H120 Q92 440 85 418Z" fill="#f8fafc"/>
<path d="M85 405 H520 L524 420 H88Z" fill="#cbd5e1"/>
<g stroke="#fff" stroke-width="7" stroke-linecap="round"><line x1="255" y1="262" x2="285" y2="285"/><line x1="285" y1="246" x2="315" y2="270"/><line x1="312" y1="232" x2="340" y2="255"/></g>
<path d="M130 330 Q170 318 215 330" stroke="#fff" stroke-width="7" fill="none" stroke-linecap="round" opacity=".8"/>
''')

P["tshirt"] = wrap("#fef9c3", "#fde68a", '''
<path d="M215 105 L120 160 L162 250 L205 228 V490 H395 V228 L438 250 L480 160 L385 105 Q300 190 215 105Z" fill="#0b5d63"/>
<path d="M215 105 Q300 190 385 105 L355 98 Q300 150 245 98Z" fill="#08464b"/>
<path d="M265 125 L300 200 L335 125 L300 118Z" fill="#0b5d63"/>
<path d="M300 200 V275" stroke="#08464b" stroke-width="5"/>
<circle cx="300" cy="222" r="6" fill="#e2e8f0"/><circle cx="300" cy="252" r="6" fill="#e2e8f0"/>
<path d="M162 250 L205 228 L205 262 L170 282Z" fill="#fff" opacity=".12"/>
<rect x="205" y="228" width="80" height="262" fill="url(#shine)" opacity=".5"/>
''')

P["backpack"] = wrap("#ede9fe", "#ddd6fe", '''
<path d="M245 130 Q245 85 300 85 Q355 85 355 130" fill="none" stroke="#78350f" stroke-width="16" stroke-linecap="round"/>
<rect x="170" y="125" width="260" height="375" rx="84" fill="#92400e"/>
<rect x="170" y="125" width="100" height="375" rx="60" fill="url(#shine)"/>
<rect x="205" y="330" width="190" height="130" rx="34" fill="#b45309"/>
<rect x="225" y="352" width="150" height="8" rx="4" fill="#78350f"/>
<rect x="288" y="344" width="24" height="30" rx="8" fill="#e2e8f0"/>
<path d="M205 220 Q300 250 395 220" stroke="#78350f" stroke-width="6" fill="none"/>
<rect x="283" y="205" width="34" height="28" rx="8" fill="#e2e8f0"/>
<rect x="150" y="230" width="26" height="180" rx="13" fill="#78350f"/>
<rect x="424" y="230" width="26" height="180" rx="13" fill="#78350f"/>
''')

P["kettle"] = wrap("#cffafe", "#a5f3fc", '''
<path d="M205 488 L225 232 Q300 185 375 232 L395 488Z" fill="#cbd5e1"/>
<path d="M205 488 L225 232 Q250 218 270 212 L250 488Z" fill="#fff" opacity=".55"/>
<ellipse cx="300" cy="226" rx="80" ry="26" fill="#94a3b8"/>
<path d="M265 214 Q300 150 335 214Z" fill="#475569"/>
<circle cx="300" cy="162" r="14" fill="#1f2937"/>
<path d="M225 262 L150 200 Q144 190 156 190 L176 190 L232 238Z" fill="#cbd5e1"/>
<path d="M378 250 Q470 250 464 352 Q460 420 392 430" fill="none" stroke="#1f2937" stroke-width="22" stroke-linecap="round"/>
<rect x="190" y="480" width="220" height="30" rx="14" fill="#1f2937"/>
<rect x="280" y="400" width="40" height="14" rx="7" fill="#22d3ee"/>
''')

P["mug"] = wrap("#fef3c7", "#fde68a", '''
<g opacity=".7" stroke="#fff" stroke-width="8" fill="none" stroke-linecap="round"><path d="M185 235 Q170 200 190 170"/><path d="M225 235 Q210 200 230 170"/></g>
<rect x="135" y="260" width="160" height="190" rx="30" fill="#f8fafc"/>
<path d="M293 295 Q360 295 355 355 Q350 410 290 410" fill="none" stroke="#f8fafc" stroke-width="26" stroke-linecap="round"/>
<rect x="135" y="260" width="160" height="62" rx="30" fill="#f97316"/>
<rect x="135" y="260" width="55" height="190" rx="28" fill="#fff" opacity=".5"/>
<rect x="330" y="320" width="150" height="170" rx="28" fill="#0b5d63"/>
<path d="M478 350 Q535 350 530 400 Q526 445 478 445" fill="none" stroke="#0b5d63" stroke-width="22" stroke-linecap="round"/>
<rect x="330" y="320" width="50" height="170" rx="26" fill="#fff" opacity=".18"/>
<rect x="330" y="320" width="150" height="40" rx="20" fill="#08464b"/>
''')

P["lamp"] = wrap("#fef9c3", "#fef08a", '''
<circle cx="300" cy="260" r="190" fill="#fde047" opacity=".25"/>
<path d="M215 135 H385 L430 285 H170Z" fill="#f59e0b"/>
<path d="M215 135 H260 L225 285 H170Z" fill="#fff" opacity=".3"/>
<ellipse cx="300" cy="135" rx="85" ry="14" fill="#d97706"/>
<ellipse cx="300" cy="285" rx="130" ry="14" fill="#fcd34d" opacity=".85"/>
<rect x="291" y="290" width="18" height="190" rx="8" fill="#334155"/>
<ellipse cx="300" cy="490" rx="90" ry="20" fill="#1f2937"/>
<rect x="210" y="478" width="180" height="14" rx="7" fill="#334155"/>
''')

P["airfryer"] = wrap("#e5e7eb", "#d1d5db", '''
<rect x="160" y="115" width="280" height="385" rx="70" fill="#1f2937"/>
<rect x="160" y="115" width="110" height="385" rx="70" fill="url(#shine)"/>
<rect x="195" y="150" width="210" height="70" rx="22" fill="#111827"/>
<circle cx="240" cy="185" r="22" fill="#374151"/><circle cx="240" cy="185" r="9" fill="#f97316"/>
<text x="300" y="196" font-family="Arial" font-weight="700" font-size="30" fill="#22d3ee">180</text>
<rect x="195" y="260" width="210" height="190" rx="24" fill="#374151"/>
<rect x="255" y="300" width="90" height="16" rx="8" fill="#111827"/>
<g stroke="#4b5563" stroke-width="5" stroke-linecap="round"><line x1="215" y1="468" x2="385" y2="468"/><line x1="215" y1="480" x2="385" y2="480"/></g>
''')

P["yogamat"] = wrap("#ccfbf1", "#99f6e4", '''
<rect x="170" y="240" width="300" height="170" rx="6" fill="#7c3aed"/>
<rect x="170" y="240" width="300" height="30" fill="#fff" opacity=".18"/>
<circle cx="165" cy="325" r="85" fill="#6d28d9"/>
<circle cx="165" cy="325" r="85" fill="url(#shine)"/>
<circle cx="165" cy="325" r="60" fill="none" stroke="#a78bfa" stroke-width="10"/>
<circle cx="165" cy="325" r="36" fill="none" stroke="#a78bfa" stroke-width="10"/>
<circle cx="165" cy="325" r="12" fill="#a78bfa"/>
<rect x="380" y="228" width="34" height="194" rx="6" fill="#1f2937"/>
<path d="M170 410 H470" stroke="#5b21b6" stroke-width="6"/>
''')

P["dumbbell"] = wrap("#e2e8f0", "#cbd5e1", '''
<rect x="190" y="286" width="220" height="28" rx="14" fill="#94a3b8"/>
<rect x="215" y="275" width="170" height="50" rx="22" fill="#475569"/>
<g fill="#1f2937"><polygon points="140,255 168,215 208,215 236,255 236,345 208,385 168,385 140,345"/><polygon points="364,255 392,215 432,215 460,255 460,345 432,385 392,385 364,345"/></g>
<g fill="#374151"><polygon points="100,270 120,240 150,240 170,270 170,330 150,360 120,360 100,330"/><polygon points="430,270 450,240 480,240 500,270 500,330 480,360 450,360 430,330"/></g>
<rect x="150" y="225" width="22" height="150" rx="8" fill="#fff" opacity=".1"/>
<text x="188" y="308" font-family="Arial" font-weight="800" font-size="30" fill="#fff" opacity=".85" text-anchor="middle">5</text>
<text x="412" y="308" font-family="Arial" font-weight="800" font-size="30" fill="#fff" opacity=".85" text-anchor="middle">5</text>
''')

P["football"] = wrap("#dcfce7", "#86efac", '''
<circle cx="300" cy="305" r="170" fill="#fff"/>
<polygon points="300,225 366,273 341,350 259,350 234,273" fill="#111827"/>
<g stroke="#111827" stroke-width="6" stroke-linecap="round"><line x1="300" y1="225" x2="300" y2="160"/><line x1="366" y1="273" x2="426" y2="248"/><line x1="341" y1="350" x2="388" y2="408"/><line x1="259" y1="350" x2="212" y2="408"/><line x1="234" y1="273" x2="174" y2="248"/></g>
<g fill="#111827"><polygon points="300,160 340,135 380,150 366,190 318,190" opacity=".9"/><polygon points="300,160 260,135 220,150 234,190 282,190" opacity=".9"/><polygon points="426,248 450,300 436,350 400,340 392,282"/><polygon points="174,248 150,300 164,350 200,340 208,282"/><polygon points="388,408 340,440 300,462 330,418 368,392"/><polygon points="212,408 260,440 300,462 270,418 232,392"/></g>
<circle cx="300" cy="305" r="170" fill="none" stroke="#cbd5e1" stroke-width="4"/>
<ellipse cx="250" cy="215" rx="60" ry="30" fill="#fff" opacity=".5" transform="rotate(-30 250 215)"/>
''')

for name, svg in P.items():
    with open(os.path.join(OUT, name + ".svg"), "w", encoding="utf-8") as f:
        f.write(svg)

# Placeholder (jab product ki image na ho)
with open(os.path.join(OUT, "..", "placeholder.svg"), "w", encoding="utf-8") as f:
    f.write('''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 600 600"><rect width="600" height="600" fill="#e8eef1"/><g fill="none" stroke="#9aa9b4" stroke-width="14" stroke-linecap="round" stroke-linejoin="round"><rect x="170" y="200" width="260" height="210" rx="20"/><circle cx="240" cy="270" r="26"/><path d="M190 390 L270 320 L330 370 L380 330 L420 370"/></g></svg>''')
print("images:", len(P))
