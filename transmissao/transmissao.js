/* AMS2 Overlay - widgets de transmissão.
   Cada elemento com data-w="nome" vira um widget: torre, sessao, piloto, batalha, mapa, eventos, resultado, punicoes.
   Os dados chegam ao vivo do AMS2 Overlay (servidor local) por /api/eventos. */
'use strict';
(function () {
  const Q = new URLSearchParams(location.search);
  const $ = (sel, root) => (root || document).querySelector(sel);
  const esc = (s) => String(s == null ? '' : s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
  const ACENTOS = { 'CLASSIFICACAO': 'CLASSIFICAÇÃO', 'SESSAO': 'SESSÃO', 'VOLTA DE APRESENTACAO': 'VOLTA DE APRESENTAÇÃO', 'LIDER': 'LÍDER' };
  const bonito = (s) => ACENTOS[s] || s || '';

  // ------------------------------------------------------------ conexão
  const Live = { s: null, mapa: null, mapaVersao: -1, ouvintes: [] };

  function receber(s) {
    Live.s = s;
    if (s.estilo) aplicarEstilo(s.estilo);
    if (s.mapaVersao != null && s.mapaVersao !== Live.mapaVersao) {
      Live.mapaVersao = s.mapaVersao;
      fetch('/api/mapa').then((r) => r.json()).then((m) => { Live.mapa = m; avisar(true); }).catch(() => {});
    }
    avisar(false);
  }
  function avisar(mapaNovo) { Live.ouvintes.forEach((f) => { try { f(Live.s, mapaNovo); } catch (e) { console.error(e); } }); }

  let corAtual = '';
  function aplicarEstilo(st) {
    if (!st.cor || st.cor === corAtual) return;
    corAtual = st.cor;
    const r = document.documentElement.style;
    r.setProperty('--destaque', st.cor);
    const m = /^#?([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(st.cor);
    if (m) {
      const rgb = parseInt(m[1], 16) + ',' + parseInt(m[2], 16) + ',' + parseInt(m[3], 16);
      r.setProperty('--destaque-fundo', 'rgba(' + rgb + ',0.30)');
      r.setProperty('--destaque-fundo2', 'rgba(' + rgb + ',0.22)');
    }
  }

  function conectar() {
    if (window.EventSource) {
      const es = new EventSource('/api/eventos');
      es.addEventListener('estado', (ev) => { try { receber(JSON.parse(ev.data)); } catch (e) { } });
      es.onerror = () => { if (Live.s) receber(Object.assign({}, Live.s, { conectado: false })); };
    } else {
      setInterval(() => fetch('/api/estado').then((r) => r.json()).then(receber).catch(() => {}), 250);
    }
  }

  const porI = (s, i) => (s.lista || []).find((c) => c.i === i);
  function progresso(ss) {
    if (ss.finalizada) return '<span class="lbl">BANDEIRADA</span>';
    if (ss.restante != null) {
      const t = Math.max(0, ss.restante), h = Math.floor(t / 3600), m = Math.floor(t % 3600 / 60), sg = Math.floor(t % 60);
      return (h > 0 ? h + ':' + String(m).padStart(2, '0') : String(m).padStart(2, '0')) + ':' + String(sg).padStart(2, '0');
    }
    if (ss.voltas > 0) {
      if (ss.corrida && ss.volta >= ss.voltas) return '<span class="lbl">ÚLTIMA VOLTA</span>';
      return '<span class="lbl">VOLTA</span>' + Math.min(ss.volta, ss.voltas) + '<span class="de">/' + ss.voltas + '</span>';
    }
    return '';
  }

  // ------------------------------------------------------------ widgets
  const W = {};

  W.torre = function (root) {
    const maxLinhas = parseInt(Q.get('linhas') || '24', 10);
    // v5.1: sigla ou nome segue o atalho do app (cena.siglas); ?nomes=1 deixa sempre o nome inteiro
    const fixoNomes = Q.get('nomes') === '1';
    // v5.2: coluna Última volta (?ultima=0 tira) e largura pelo nome mais longo da lista (pedido do autor, 04/12)
    const comUltima = Q.get('ultima') !== '0';
    const H = 32;
    root.classList.add('torre', 'oculto');
    root.innerHTML = '<div class="t-topo"><div class="t-liga"></div><div class="t-prog num"></div></div><div class="t-flag"></div>' +
                     '<div class="t-modo"><span class="t-c1"></span>' + (comUltima ? '<span class="t-c2">ÚLTIMA</span>' : '') + '</div><div class="t-lista"><div class="linha medida"></div></div>';
    const liga = $('.t-liga', root), prog = $('.t-prog', root), flag = $('.t-flag', root), modo = $('.t-c1', root), lista = $('.t-lista', root),
          medida = $('.medida', root);
    const linhas = new Map(), antes = new Map(), mudou = new Map();
    let medidaChave = '';
    function nova() {
      const e = document.createElement('div');
      e.className = 'linha';
      e.innerHTML = '<span class="l-pos num"></span><span class="l-cor"></span><span class="l-nome"></span><span class="l-num"></span><span class="l-pun"></span><span class="l-ganho num"></span>' +
                    '<span class="l-seta"></span><span class="l-roxo"></span><span class="l-gap num"></span>' + (comUltima ? '<span class="l-ult num"></span>' : '');
      return { el: e, pos: $('.l-pos', e), cor: $('.l-cor', e), nome: $('.l-nome', e), num: $('.l-num', e), pun: $('.l-pun', e), ganho: $('.l-ganho', e), gap: $('.l-gap', e), ult: $('.l-ult', e) };
    }
    // Linha invisível que fica no fluxo com todos os textos empilhados em cada coluna: o quadro
    // (width: max-content) fica da largura da linha mais larga, e as linhas animadas (absolutas) usam essa largura.
    function medir(textos) {
      const chave = JSON.stringify(textos);
      if (chave === medidaChave) return;
      medidaChave = chave;
      const col = (cls, arr) => '<span class="' + cls + '">' + arr.map((t) => '<div>' + esc(t) + '</div>').join('') + '</span>';
      medida.innerHTML = '<span class="l-pos num">' + textos.pos + '</span><span class="l-cor"></span>' + col('l-nome', textos.nome) +
        (textos.num.length ? col('l-num', textos.num) : '') + (textos.pun ? '<span class="l-pun pun-ADV">ADV</span>' : '') +
        (textos.ganho.length ? col('l-ganho num', textos.ganho) : '') + '<span class="l-seta"></span>' + (textos.roxo ? '<span class="l-roxo" style="display:block"></span>' : '') +
        col('l-gap num', textos.gap) + (comUltima ? col('l-ult num', textos.ult) : '');
    }
    return function (s) {
      const ok = s.conectado && s.lista && s.lista.length > 0;
      root.classList.toggle('oculto', !ok);
      if (!ok) return;
      const ss = s.sessao;
      liga.textContent = s.estilo.titulo || '';
      prog.innerHTML = progresso(ss);
      flag.className = 't-flag ' + (ss.bandeira || '');
      let m = s.cena.torreModo;
      if (m === 'alternar') m = Math.floor(Date.now() / 8000) % 2 ? 'lider' : 'intervalo';
      if (!ss.corrida) m = 'lider';
      modo.textContent = ss.corrida ? (m === 'lider' ? 'DIFERENÇA PARA O LÍDER' : 'INTERVALO') : 'MELHOR VOLTA';
      const carros = s.lista.slice(0, maxLinhas);
      lista.style.height = carros.length * H + 'px';
      const vistos = new Set(), agora = Date.now();
      const med = { pos: String(carros.length), nome: [], num: [], pun: false, ganho: [], roxo: false, gap: [], ult: [] };
      carros.forEach((c, k) => {
        vistos.add(c.i);
        let L = linhas.get(c.i);
        if (!L) { L = nova(); linhas.set(c.i, L); L.el.style.transform = 'translateY(' + k * H + 'px)'; lista.appendChild(L.el); }
        const p0 = antes.get(c.i);
        if (p0 && p0 !== c.pos && ss.corrida) mudou.set(c.i, { dir: c.pos < p0 ? 'sobe' : 'desce', ate: agora + 4000 });
        antes.set(c.i, c.pos);
        const mv = mudou.get(c.i), dir = mv && mv.ate > agora ? mv.dir : '';
        const fora = c.estado === 'abandono' || c.estado === 'desclassificado';
        L.el.style.transform = 'translateY(' + k * H + 'px)';
        L.el.className = 'linha' + (c.pos === 1 ? ' p1' : '') + (c.i === s.foco ? ' foco' : '') + (c.estado === 'box' ? ' box' : '') +
                         (fora ? ' fora' : '') + (dir ? ' ' + dir : '') + (c.melhorSessao ? ' roxo' : '');
        L.pos.textContent = c.pos;
        L.cor.style.background = c.cor;
        L.nome.textContent = fixoNomes || s.cena.siglas === false ? c.nome : c.sigla;
        // posições ganhas (▲ verde) ou perdidas (▼ vermelho) desde a largada, só na corrida
        const gn = ss.corrida && s.cena.posicoes !== false && typeof c.ganho === 'number' ? c.ganho : null;
        L.ganho.textContent = gn === null ? '' : (gn > 0 ? '▲ ' + gn : (gn < 0 ? '▼ ' + (-gn) : '–'));
        L.ganho.className = 'l-ganho num' + (gn === null ? '' : (gn > 0 ? ' ganhou' : (gn < 0 ? ' perdeu' : ' igual')));
        L.num.textContent = c.numero ? '#' + c.numero : '';
        L.pun.textContent = c.pun || ''; // punição de agora: DT, SG, ADV ou DSQ
        L.pun.className = 'l-pun' + (c.pun ? ' pun-' + c.pun : '');
        let gap = m === 'lider' ? c.gap : c.int;
        if (k === 0 && ss.corrida) gap = 'LÍDER';
        if (c.estado === 'box') gap = 'BOX';
        else if (c.estado === 'abandono') gap = 'ABANDONO';
        else if (c.estado === 'desclassificado') gap = 'DSQ';
        L.gap.textContent = bonito(gap);
        if (L.ult) {
          L.ult.textContent = c.ultima || '-';
          L.ult.className = 'l-ult num' + (c.ultimaTipo ? ' ' + c.ultimaTipo : '');
        }
        med.nome.push(L.nome.textContent);
        if (L.num.textContent) med.num.push(L.num.textContent);
        if (c.pun) med.pun = true;
        if (L.ganho.textContent) med.ganho.push(L.ganho.textContent);
        if (c.melhorSessao) med.roxo = true;
        // a coluna do meio alterna Intervalo e Diferença: mede as duas para o quadro não mudar de largura
        med.gap.push(L.gap.textContent, bonito(c.gap), bonito(c.int));
        med.ult.push(c.ultima || '-');
      });
      medir(med);
      linhas.forEach((L, i) => { if (!vistos.has(i)) { L.el.remove(); linhas.delete(i); antes.delete(i); } });
    };
  };

  const ICONES = {
    sol: '<svg viewBox="0 0 24 24" fill="none" stroke="#ffcc33" stroke-width="2" stroke-linecap="round"><circle cx="12" cy="12" r="4.5"/><path d="M12 2v2.5M12 19.5V22M2 12h2.5M19.5 12H22M4.9 4.9l1.8 1.8M17.3 17.3l1.8 1.8M4.9 19.1l1.8-1.8M17.3 6.7l1.8-1.8"/></svg>',
    chuva: '<svg viewBox="0 0 24 24" fill="none" stroke="#6fb4ff" stroke-width="2" stroke-linecap="round"><path d="M7 15a5 5 0 1 1 1.2-9.9A6 6 0 0 1 19 9a4 4 0 0 1-1 7.9H7z"/><path d="M8 19l-1 2.5M12 19l-1 2.5M16 19l-1 2.5"/></svg>'
  };

  W.sessao = function (root) {
    root.classList.add('sessao', 'oculto');
    root.innerHTML = '<div class="s-flag"></div><div class="s-liga"></div><div class="s-tipo"></div><div class="s-pista"></div>' +
                     '<div class="s-prog num"></div><div class="s-clima"><span class="s-ico"></span><span class="s-temp num"></span></div>';
    const flag = $('.s-flag', root), liga = $('.s-liga', root), tipo = $('.s-tipo', root), pista = $('.s-pista', root),
          prog = $('.s-prog', root), ico = $('.s-ico', root), temp = $('.s-temp', root);
    return function (s) {
      root.classList.toggle('oculto', !s.conectado || !s.sessao);
      if (!s.conectado || !s.sessao) return;
      const ss = s.sessao;
      const b = s.estilo.barra || {}; // partes ligadas nas opções do widget (padrão: todas)
      flag.className = 's-flag ' + (ss.bandeira || '');
      flag.style.display = b.bandeira === false ? 'none' : '';
      liga.textContent = s.estilo.titulo || '';
      liga.style.display = s.estilo.titulo && b.titulo !== false ? '' : 'none';
      tipo.textContent = bonito(ss.tipo);
      tipo.style.display = b.sessao === false ? 'none' : '';
      pista.textContent = ss.pista;
      pista.style.display = b.pista === false ? 'none' : '';
      prog.innerHTML = progresso(ss);
      const chove = ss.chuva > 0.02;
      ico.innerHTML = chove ? ICONES.chuva : ICONES.sol;
      temp.innerHTML = 'AR ' + ss.ar + '°  ·  PISTA ' + ss.asfalto + '°' + (ss.vento != null ? '  ·  VENTO ' + ss.vento + ' km/h' : '') + (chove ? '  ·  <span class="chuva">CHUVA ' + Math.round(ss.chuva * 100) + '%</span>' : '');
    };
  };

  W.piloto = function (root) {
    const auto = Q.get('auto') === '1';
    // v5.2: S1, S2, S3 e VOLTA numa aba em cima do nome (?setores=0 tira)
    const comSetores = Q.get('setores') !== '0';
    let foco = null, ate = 0;
    root.classList.add('pfoco', 'oculto');
    const ROT = ['S1', 'S2', 'S3', 'VOLTA'];
    root.innerHTML = (comSetores ? '<div class="p-setores">' + ROT.map((r, n) => '<div class="st' + (n === 3 ? ' volta' : '') + '"><div class="l1"><span class="lbl">' + r + '</span><b class="num"></b></div><div class="dif num"></div></div>').join('') + '</div>' : '') +
                     '<div class="piloto"><div class="p-pos"><span class="lbl">POS</span><b class="num"></b></div><div class="p-cor"></div>' +
                     '<div class="p-info"><div class="p-nome"></div><div class="p-carro"></div></div>' +
                     '<div class="p-dados"><div><span class="lbl">ÚLTIMA</span><b class="p-ult num"></b></div><div><span class="lbl">MELHOR</span><b class="p-mel num"></b></div>' +
                     '<div><span class="lbl">À FRENTE</span><b class="p-fre num"></b></div><div><span class="lbl">ATRÁS</span><b class="p-tra num"></b></div></div></div>';
    const pos = $('.p-pos b', root), cor = $('.p-cor', root), nome = $('.p-nome', root), carro = $('.p-carro', root),
          ult = $('.p-ult', root), mel = $('.p-mel', root), fre = $('.p-fre', root), tra = $('.p-tra', root);
    const st = Array.from(root.querySelectorAll('.p-setores .st'));
    return function (s) {
      const lista = s.lista || [];
      const k = lista.findIndex((c) => c.i === s.foco);
      const c = k >= 0 ? lista[k] : null;
      if (c && c.i !== foco) {
        foco = c.i; ate = Date.now() + 10000;
        root.classList.add('troca');
        requestAnimationFrame(() => requestAnimationFrame(() => root.classList.remove('troca')));
      }
      const ok = s.conectado && c && (!auto || Date.now() < ate);
      root.classList.toggle('oculto', !ok);
      if (!ok) return;
      pos.textContent = c.pos;
      cor.style.background = c.cor;
      nome.innerHTML = esc(c.nome) + (c.numero ? '<span class="p-num">#' + esc(c.numero) + '</span>' : '');
      carro.textContent = c.carro + (c.classe && c.classe !== c.carro ? '  ·  ' + c.classe : '');
      ult.textContent = c.ultima || '-';
      ult.className = 'p-ult num ' + (c.ultimaTipo || '');
      mel.textContent = c.melhor || '-';
      mel.className = 'p-mel num' + (c.melhorSessao ? ' roxo' : '');
      const frente = k > 0 ? lista[k - 1] : null, atras = k + 1 < lista.length ? lista[k + 1] : null;
      fre.textContent = frente ? frente.sigla + '  ' + (c.int || '') : '-';
      tra.textContent = atras ? atras.sigla + '  ' + (atras.int || '') : '-';
      const se = s.setores;
      st.forEach((e, n) => {
        const t = se ? se.t[n] : '–', cl = se ? se.c[n] : '';
        const agora = !!se && (se.agora === n || (n === 3 && se.agora >= 0));
        e.className = 'st' + (n === 3 ? ' volta' : '') + (cl ? ' ' + cl : '') + (agora && !cl ? ' agora' : '') + (t === '–' ? ' vazio' : '');
        e.querySelector('b').textContent = t;
        // v5.5: diferença para o líder embaixo (vermelho mais lento, verde mais rápido)
        const dif = e.querySelector('.dif'), dc = se && se.dc ? se.dc[n] : '';
        dif.textContent = se && se.d ? se.d[n] : '–';
        dif.className = 'dif num' + (dc ? ' ' + dc : '');
      });
    };
  };

  // v5.5: alerta de volta melhor (treino e classificação): piloto no setor 3 com S1 + S2 melhor que o da melhor volta dele
  W.volta = function (root) {
    root.classList.add('vmelhor', 'oculto');
    root.innerHTML = '<div class="vm-topo"><span class="vm-tit">VOLTA MELHOR · SETOR 3</span><span class="vm-alvo"></span></div>' +
                     '<div class="vm-corpo"><div class="vm-esq"><div class="vm-lin"><span class="vm-pos num"></span><span class="vm-cor"></span><span class="vm-nome"></span></div>' +
                     '<div class="vm-sub"><span>S1 + S2 <b class="vm-parc num"></b></span><span class="vm-p1">vs P1 <b class="num"></b></span></div></div>' +
                     '<div class="vm-dir"><b class="num"></b><span class="lbl">VS MELHOR DELE</span></div></div>';
    const alvo = $('.vm-alvo', root), pos = $('.vm-pos', root), cor = $('.vm-cor', root), nome = $('.vm-nome', root),
          parc = $('.vm-parc', root), p1 = $('.vm-p1', root), p1b = $('.vm-p1 b', root), ganho = $('.vm-dir b', root);
    return function (s) {
      const v = s.voltaMelhor, c = v && porI(s, v.i);
      const ok = s.conectado && c;
      root.classList.toggle('oculto', !ok);
      if (!ok) return;
      root.classList.toggle('pole', !!v.pole);
      alvo.textContent = v.alvo;
      pos.textContent = 'P' + c.pos;
      cor.style.background = c.cor;
      nome.textContent = c.nome;
      parc.textContent = v.parcial;
      p1.style.display = v.vsP1 ? '' : 'none';
      p1b.textContent = v.vsP1;
      p1b.className = 'num' + (v.vsP1Tipo ? ' ' + v.vsP1Tipo : '');
      ganho.textContent = v.ganho;
    };
  };

  W.batalha = function (root) {
    let chave = '', hist = [];
    root.classList.add('batalha', 'oculto');
    root.innerHTML = '<div class="b-topo"><span class="b-tit"></span><span class="b-tend"></span></div>' +
                     '<div class="b-corpo"><div class="b-carros"><div class="b-carro b-f"></div><div class="b-carro b-t"></div></div>' +
                     '<div class="b-gap"><b class="num"></b><span class="lbl">SEGUNDOS</span></div></div>';
    const tit = $('.b-tit', root), tend = $('.b-tend', root), f = $('.b-f', root), t = $('.b-t', root), gap = $('.b-gap b', root);
    const linha = (c) => '<span class="b-pos num">' + c.pos + '</span><span class="b-cor" style="background:' + esc(c.cor) + '"></span><span class="b-nome">' + esc(c.nome) + '</span>';
    return function (s) {
      const b = s.batalha, cf = b && porI(s, b.frente), ct = b && porI(s, b.tras);
      const ok = s.conectado && cf && ct;
      root.classList.toggle('oculto', !ok);
      if (!ok) { chave = ''; hist = []; return; }
      const k = cf.i + '-' + ct.i;
      if (k !== chave) { chave = k; hist = []; }
      const agora = Date.now();
      hist.push([agora, b.gap]);
      while (hist.length && agora - hist[0][0] > 4000) hist.shift();
      const delta = hist[0][1] - b.gap;
      tit.textContent = 'BATALHA PELA P' + b.pos;
      tend.textContent = delta > 0.05 ? 'APROXIMANDO' : (delta < -0.05 ? 'AFASTANDO' : 'ESTÁVEL');
      tend.className = 'b-tend ' + (delta > 0.05 ? 'perto' : (delta < -0.05 ? 'longe' : ''));
      f.innerHTML = linha(cf);
      t.innerHTML = linha(ct);
      gap.textContent = b.gap.toFixed(2);
    };
  };

  W.mapa = function (root) {
    const espelhar = Q.get('espelhar') === '1';
    root.classList.add('mapa', 'oculto');
    root.innerHTML = '<svg viewBox="0 0 1000 1000" preserveAspectRatio="xMidYMid meet"><g class="m-g"><path class="m-borda"/><path class="m-pista"/>' +
                     '<g class="m-carros"></g></g></svg><div class="m-aviso"></div>';
    const svg = $('svg', root), g = $('.m-g', root), borda = $('.m-borda', root), pista = $('.m-pista', root), carros = $('.m-carros', root), aviso = $('.m-aviso', root);
    const pontos = new Map();
    let pronto = false, eixo = 1;
    const NS = 'http://www.w3.org/2000/svg';
    function montar(m) {
      const p = (m && m.pontos) || [];
      pronto = p.length > 20;
      if (!pronto) return;
      let x0 = 1, y0 = 1, x1 = 0, y1 = 0;
      p.forEach((q) => { x0 = Math.min(x0, q[0]); y0 = Math.min(y0, q[1]); x1 = Math.max(x1, q[0]); y1 = Math.max(y1, q[1]); });
      const pad = 0.06;
      // a caixa acompanha o formato da pista (pista larga = mapa mais baixo)
      const asp = (y1 - y0 + 2 * pad) / (x1 - x0 + 2 * pad);
      root.style.height = Math.round(root.clientWidth * Math.max(0.45, Math.min(1.25, asp))) + 'px';
      svg.setAttribute('viewBox', ((x0 - pad) * 1000).toFixed(0) + ' ' + ((y0 - pad) * 1000).toFixed(0) + ' ' + ((x1 - x0 + 2 * pad) * 1000).toFixed(0) + ' ' + ((y1 - y0 + 2 * pad) * 1000).toFixed(0));
      eixo = x0 + x1;
      const mx = (v) => (espelhar ? eixo - v : v);
      const d = 'M' + p.map((q) => (mx(q[0]) * 1000).toFixed(1) + ',' + (q[1] * 1000).toFixed(1)).join('L') + (m.completo > 0.9 ? 'Z' : '');
      borda.setAttribute('d', d); pista.setAttribute('d', d);
    }
    return function (s, mapaNovo) {
      if (mapaNovo || (!pronto && Live.mapa)) montar(Live.mapa);
      const ok = s.conectado && s.lista;
      root.classList.toggle('oculto', !ok);
      if (!ok) return;
      aviso.textContent = pronto ? '' : 'APRENDENDO O TRAÇADO...';
      if (!pronto) return;
      const vistos = new Set();
      s.lista.slice().reverse().forEach((c) => {
        if (c.x == null || c.estado === 'abandono' || c.estado === 'desclassificado') return;
        vistos.add(c.i);
        let n = pontos.get(c.i);
        if (!n) {
          n = document.createElementNS(NS, 'g');
          n.innerHTML = '<circle r="26"></circle><text></text><text class="m-rotulo" x="40" y="-30"></text>';
          carros.appendChild(n);
          pontos.set(c.i, n);
        }
        const foco = c.i === s.foco;
        n.setAttribute('class', 'm-carro' + (foco ? ' foco' : '') + (c.estado === 'box' ? ' box' : ''));
        const ci = n.children[0], tx = n.children[1], rot = n.children[2];
        const x = (espelhar ? eixo - c.x : c.x) * 1000, y = c.y * 1000;
        ci.setAttribute('cx', x); ci.setAttribute('cy', y); ci.setAttribute('r', foco ? 34 : 26);
        ci.setAttribute('fill', foco ? 'var(--destaque)' : (c.pos === 1 ? '#d6aa28' : c.cor));
        tx.setAttribute('x', x); tx.setAttribute('y', y); tx.textContent = c.pos;
        rot.setAttribute('x', x + 44); rot.setAttribute('y', y - 34); rot.textContent = foco ? c.sigla : '';
        if (foco) carros.appendChild(n); // foco por cima
      });
      pontos.forEach((n, i) => { if (!vistos.has(i)) { n.remove(); pontos.delete(i); } });
    };
  };

  W.eventos = function (root) {
    const dur = parseFloat(Q.get('segundos') || '8');
    const cards = new Map();
    root.classList.add('eventos');
    return function (s) {
      const lista = (s.conectado && s.eventos ? s.eventos : []).filter((e) => e.idade < dur);
      const vivos = new Set(lista.map((e) => e.id));
      lista.slice(-4).forEach((e) => {
        if (cards.has(e.id)) return;
        const c = document.createElement('div');
        c.className = 'ev ev-' + e.tipo;
        c.innerHTML = '<div class="ev-tit">' + esc(e.titulo) + '</div><div class="ev-txt">' + esc(e.texto) + '</div>';
        root.prepend(c);
        requestAnimationFrame(() => requestAnimationFrame(() => c.classList.add('in')));
        cards.set(e.id, c);
      });
      cards.forEach((c, id) => {
        if (vivos.has(id)) return;
        c.classList.remove('in'); c.classList.add('out');
        setTimeout(() => c.remove(), 600);
        cards.delete(id);
      });
    };
  };

  W.resultado = function (root) {
    let ultimo = 0;
    root.classList.add('resultado', 'oculto');
    return function (s) {
      const ok = s.conectado && s.cena && s.cena.resultado && s.lista;
      root.classList.toggle('oculto', !ok);
      if (!ok || Date.now() - ultimo < 1000) return;
      ultimo = Date.now();
      const ss = s.sessao, corrida = ss.corrida;
      const titulo = ss.finalizada ? 'RESULTADO FINAL' : (corrida ? 'CLASSIFICAÇÃO' : 'TEMPOS');
      const inv = Q.get('invalidas') !== '0'; // voltas invalidadas na sessão (organização)
      // v5.2: igual ao quadro completo da tela: linhas, sigla ou nome (Ctrl+S), ▲▼ desde a largada e punição
      const lista = s.lista.slice(0, parseInt(Q.get('linhas') || String(s.cena.linhas || 12), 10));
      const nomes = Q.get('nomes') === '1' || s.cena.siglas === false;
      const ganhos = corrida && s.cena.posicoes !== false;
      const ganho = (g) => typeof g !== 'number' ? '' : (g > 0 ? '<span class="ganhou">▲ ' + g + '</span>' : (g < 0 ? '<span class="perdeu">▼ ' + (-g) + '</span>' : '<span class="igual">–</span>'));
      // monomarca (todos com o mesmo carro): sem coluna de carro; o carro vai para a linha de baixo do título
      const umCarro = lista.every(c => c.carro === lista[0].carro) ? (lista[0] ? lista[0].carro : '') : null;
      const tipo = bonito(ss.tipo), tipoFrase = tipo.charAt(0) + tipo.slice(1).toLowerCase(); // "Corrida", como na tela
      let h = '<div class="r-topo"><div><div class="r-tit">' + titulo + '</div><div class="r-sub">' + esc(tipoFrase) + '  ·  ' + esc(ss.pista) +
              (umCarro ? '  ·  ' + esc(umCarro) : '') + '</div></div><div class="r-liga">' + esc(s.estilo.titulo || '') + '</div></div>';
      h += '<table class="r-tab num"><tr><th>POS</th><th></th><th>PILOTO</th>' + (ganhos ? '<th></th>' : '') + (umCarro === null ? '<th>CARRO</th>' : '') + (corrida ? '<th class="c-dir">VOLTAS</th>' : '') +
           '<th class="c-dir">' + (corrida ? 'DIFERENÇA' : 'DIFERENÇA') + '</th><th class="c-dir">MELHOR VOLTA</th>' + (corrida ? '<th class="c-dir">PARADAS</th>' : '') +
           (inv ? '<th class="c-dir">INVÁLIDAS</th>' : '') + '</tr>';
      lista.forEach((c, k) => {
        const fora = c.estado === 'abandono' || c.estado === 'desclassificado';
        let dif = k === 0 ? (corrida ? (ss.finalizada ? 'VENCEDOR' : 'LÍDER') : c.melhor) : c.gap;
        if (fora) dif = '<span class="fora">' + (c.estado === 'abandono' ? 'ABANDONO' : 'DSQ') + '</span>';
        else dif = esc(bonito(dif));
        h += '<tr class="' + (k === 0 ? 'p1 ' : '') + (c.i === s.foco ? 'foco' : '') + '"><td class="c-pos">' + c.pos + '</td><td class="c-cor"><span style="background:' + esc(c.cor) +
             '"></span></td><td class="c-nome">' + esc(nomes ? c.nome : c.sigla) + (c.pun ? ' <span class="p-tag pun-' + esc(c.pun) + '">' + esc(c.pun) + '</span>' : '') + '</td>' +
             (ganhos ? '<td class="c-ganho">' + ganho(c.ganho) + '</td>' : '') + (umCarro === null ? '<td class="c-carro">' + esc(c.carro) + '</td>' : '') +
             (corrida ? '<td class="c-dir">' + c.completas + '</td>' : '') + '<td class="c-dir">' + dif + '</td><td class="c-dir' + (c.melhorSessao ? ' roxo' : '') + '">' +
             esc(c.melhor || '-') + '</td>' + (corrida ? '<td class="c-dir">' + c.paradas + '</td>' : '') +
             (inv ? '<td class="c-dir' + (c.inv >= 3 ? ' amarelo' : '') + '">' + (c.inv || 0) + '</td>' : '') + '</tr>';
      });
      root.innerHTML = h + '</table>';
    };
  };

  W.punicoes = function (root) {
    // quem está punido: pendentes, desclassificados, advertências do último minuto e "cumpriu" dos últimos 30 s
    root.classList.add('punicoes', 'oculto');
    let ultimo = '';
    return function (s) {
      const lista = s.conectado && s.punicoes ? s.punicoes : [];
      root.classList.toggle('oculto', lista.length === 0);
      const h = '<div class="p-topo">PUNIÇÕES</div>' + lista.map((p) =>
        '<div class="p-linha' + (p.tipo === 'OK' ? ' feito' : '') + '"><span class="p-tag pun-' + esc(p.tipo) + '">' + esc(p.tipo) + '</span>' +
        '<span class="p-txt"><b>' + esc(p.nome) + '</b><small>' + esc(p.texto) + '</small></span><span class="p-volta num">' + (p.volta ? 'V ' + p.volta : '') + '</span></div>').join('');
      if (h !== ultimo) { root.innerHTML = h; ultimo = h; }
    };
  };

  // ------------------------------------------------------------ montagem
  function iniciar() {
    if (/[?&]completa=1/.test(location.search)) document.body.classList.add('completa'); // torre com cabeçalho, barra com volta e clima
    document.querySelectorAll('[data-w]').forEach((n) => {
      const f = W[n.getAttribute('data-w')];
      if (f) Live.ouvintes.push(f(n));
    });
    const ag = $('.aguardando');
    if (ag) Live.ouvintes.push((s) => { ag.classList.toggle('oculto', !!s.conectado); });
    conectar();
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', iniciar); else iniciar();
})();
