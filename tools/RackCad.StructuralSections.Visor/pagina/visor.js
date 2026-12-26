// Los dibujos, las distancias y los resultados ya vienen escritos en la página. Aquí solo se elige cuál se
// ve, se encienden o apagan líneas y se mueve el encuadre. Ninguna cuenta de geometría: lo vigila INV-07.
(function () {
  'use strict';

  function uno(id) { return document.getElementById(id); }
  function todos(selector) { return Array.prototype.slice.call(document.querySelectorAll(selector)); }

  var medidas = JSON.parse(uno('medidas').textContent);
  var dibujos = uno('dibujos');
  var marcas = uno('marcas');
  var actual = null;
  var encuadre = null;

  function elegido(control) { return control.options[control.selectedIndex]; }
  function propia() { return elegido(uno('pieza')).getAttribute('data-propia'); }
  function posicion() { return uno('giro').value + '_' + uno('espejo').value; }
  function vuelta() { return uno('camara').value.indexOf('vuelta-') === 0; }
  function identificador() { return uno('pieza').value + '_' + posicion() + '_' + uno('camara').value; }

  function ponerPosicion(texto) {
    var partes = texto.split('_');
    uno('giro').value = partes[0];
    uno('espejo').value = partes[1];
  }

  // ---------------------------------------------------------------- qué dibujo se ve

  function mostrar() {
    var nuevo = uno(identificador());
    if (actual) { actual.hidden = true; }
    nuevo.hidden = false;

    // Entre dibujos con un marco del mismo tamaño se conserva lo ampliado, y el encuadre sigue a la pieza.
    var antes = actual && marcoDe(actual);
    var ahora = marcoDe(nuevo);
    actual = nuevo;
    if (antes && antes[2] === ahora[2] && antes[3] === ahora[3]) {
      encuadre.x = encuadre.x - antes[0] + ahora[0];
      encuadre.y = encuadre.y - antes[1] + ahora[1];
    } else {
      encuadrar();
    }

    todos('.pieza').forEach(function (parte) { parte.hidden = parte.getAttribute('data-pieza') !== uno('pieza').value; });
    todos('[data-ir]').forEach(function (boton) { boton.setAttribute('aria-current', boton.getAttribute('data-ir') === nuevo.id ? 'true' : 'false'); });

    var esControl = uno('pieza').value.indexOf('control') === 0;
    var esPropia = posicion() === propia();
    uno('giro').disabled = esControl;
    uno('espejo').disabled = esControl;
    uno('propia').disabled = esPropia;
    uno('vuelta').disabled = esControl || !esPropia;
    uno('anterior').disabled = !vuelta();
    uno('siguiente').disabled = !vuelta();

    var conTabla = Boolean(nuevo.querySelector('.tabla'));
    uno('tabla').disabled = !conTabla;
    uno('sin-tabla').hidden = conTabla;

    nuevo.querySelector('svg').appendChild(marcas);
    medir();
    pintar();
  }

  function cambiarPieza() {
    var esControl = uno('pieza').value.indexOf('control') === 0;
    ponerPosicion(propia());
    if (esControl && vuelta()) { uno('camara').value = 'isometrica'; }
    llenarEsquinas();
    mostrar();
  }

  function cambiarPosicion() {
    if (vuelta() && posicion() !== propia()) { uno('camara').value = 'isometrica'; }
    mostrar();
  }

  function dar(paso) {
    var opciones = todos('#vuelta option');
    var lugar = opciones.indexOf(elegido(uno('camara'))) + paso;
    if (lugar < 0) { lugar = opciones.length - 1; }
    if (lugar === opciones.length) { lugar = 0; }
    uno('camara').value = opciones[lugar].value;
    mostrar();
  }

  function ir(id) {
    var partes = id.split('_');
    uno('pieza').value = partes[0];
    cambiarPieza();
    uno('camara').value = partes[3];
    mostrar();
  }

  // ---------------------------------------------------------------- líneas y tabla

  function encender() {
    todos('#lineas input').forEach(function (casilla) { dibujos.classList.toggle('sin-' + casilla.value, !casilla.checked); });
    dibujos.classList.toggle('con-tabla', uno('tabla').checked);
  }

  // ---------------------------------------------------------------- medir

  function llenarEsquinas() {
    var nombres = medidas[uno('pieza').value].nombres;

    ['de', 'a'].forEach(function (id) {
      var lista = uno(id);
      var antes = lista.options.length ? elegido(lista).textContent : '';
      lista.textContent = '';
      lista.appendChild(new Option('Elige una esquina', ''));
      nombres.forEach(function (nombre, i) { lista.appendChild(new Option(nombre, String(i))); });
      // Otra pieza puede no tener una esquina con ese nombre: entonces no queda ninguna elegida.
      lista.value = String(nombres.indexOf(antes) < 0 ? '' : nombres.indexOf(antes));
    });
  }

  function entre(filas, i, j) { return i > j ? filas[i][j] : filas[j][i]; }

  function medir() {
    var de = uno('de').value;
    var a = uno('a').value;
    var datos = medidas[uno('pieza').value].posiciones[posicion()];
    var sitios = actual.querySelector('svg').getAttribute('data-esquinas').split(' ');
    var hayDos = de !== '' && a !== '' && de !== a;
    var enDibujo = datos.dibujo && datos.dibujo[uno('camara').value];

    uno('coordenadas-a').textContent = de === '' ? '—' : datos.coordenadas[Number(de)];
    uno('coordenadas-b').textContent = a === '' ? '—' : datos.coordenadas[Number(a)];
    uno('real').textContent = hayDos ? entre(datos.real, Number(de), Number(a)) + ' in' : 'Elige dos esquinas distintas';
    uno('en-dibujo').textContent = !enDibujo ? 'Solo se da en las cuatro vistas de la posición de la pieza'
      : hayDos ? entre(enDibujo, Number(de), Number(a)) + ' in' : '—';

    marcas.toggleAttribute('hidden', de === '' && a === '');
    marcar('a', de, sitios);
    marcar('b', a, sitios);

    uno('tramo').toggleAttribute('hidden', !hayDos);
    if (hayDos) { llevar(uno('tramo'), sitios[Number(de)].split(','), sitios[Number(a)].split(',')); }
  }

  function llevar(linea, desde, hasta) {
    linea.setAttribute('x1', desde[0]);
    linea.setAttribute('y1', desde[1]);
    linea.setAttribute('x2', hasta[0]);
    linea.setAttribute('y2', hasta[1]);
  }

  function marcar(letra, valor, sitios) {
    var punto = uno('punto-' + letra);
    var rotulo = uno('rotulo-' + letra);
    punto.toggleAttribute('hidden', valor === '');
    rotulo.toggleAttribute('hidden', valor === '');
    if (valor === '') { return; }

    var sitio = sitios[Number(valor)].split(',');
    llevar(punto, sitio, sitio);
    rotulo.setAttribute('x', sitio[0]);
    rotulo.setAttribute('y', sitio[1]);
    rotulo.textContent = medidas[uno('pieza').value].nombres[Number(valor)].replace(' (redondeo)', '');
  }

  // ---------------------------------------------------------------- encuadre

  function marcoDe(dibujo) { return dibujo.querySelector('svg').getAttribute('data-marco').split(' ').map(Number); }

  function encuadrar() {
    var marco = marcoDe(actual);
    encuadre = { x: marco[0], y: marco[1], ancho: marco[2], alto: marco[3], entero: marco[2] };
  }

  // Pulgadas de dibujo por punto de pantalla. El navegador centra el encuadre dentro del recuadro.
  function escala(caja) {
    var porAncho = encuadre.ancho / caja.width;
    var porAlto = encuadre.alto / caja.height;
    return porAncho > porAlto ? porAncho : porAlto;
  }

  function pintar() {
    var svg = actual.querySelector('svg');
    svg.setAttribute('viewBox', [encuadre.x, encuadre.y, encuadre.ancho, encuadre.alto].join(' '));
    svg.classList.toggle('ampliado', encuadre.ancho < encuadre.entero);
    marcas.setAttribute('font-size', String(14 * escala(svg.getBoundingClientRect())));
  }

  function ampliar(factor, evento) {
    var caja = actual.querySelector('svg').getBoundingClientRect();
    var unidad = escala(caja);
    var centroX = encuadre.x + encuadre.ancho / 2;
    var centroY = encuadre.y + encuadre.alto / 2;
    // El punto que está bajo el cursor no se mueve.
    var fijoX = evento ? centroX + (evento.clientX - caja.left - caja.width / 2) * unidad : centroX;
    var fijoY = evento ? centroY + (evento.clientY - caja.top - caja.height / 2) * unidad : centroY;
    encuadre.x = fijoX - (fijoX - encuadre.x) * factor;
    encuadre.y = fijoY - (fijoY - encuadre.y) * factor;
    encuadre.ancho = encuadre.ancho * factor;
    encuadre.alto = encuadre.alto * factor;
    pintar();
  }

  var arrastre = null;

  dibujos.addEventListener('pointerdown', function (evento) {
    var svg = evento.target.closest('article svg');
    if (!svg || evento.button !== 0) { return; }
    arrastre = { x: evento.clientX, y: evento.clientY };
    svg.setPointerCapture(evento.pointerId);
  });

  dibujos.addEventListener('pointermove', function (evento) {
    if (!arrastre) { return; }
    var unidad = escala(actual.querySelector('svg').getBoundingClientRect());
    encuadre.x = encuadre.x - (evento.clientX - arrastre.x) * unidad;
    encuadre.y = encuadre.y - (evento.clientY - arrastre.y) * unidad;
    arrastre = { x: evento.clientX, y: evento.clientY };
    pintar();
  });

  ['pointerup', 'pointercancel'].forEach(function (fin) { dibujos.addEventListener(fin, function () { arrastre = null; }); });

  dibujos.addEventListener('wheel', function (evento) {
    if (!evento.ctrlKey || !evento.target.closest('article svg')) { return; }
    evento.preventDefault();
    ampliar(evento.deltaY < 0 ? 0.8 : 1.25, evento);
  }, { passive: false });

  // ---------------------------------------------------------------- controles

  uno('pieza').addEventListener('change', cambiarPieza);
  uno('giro').addEventListener('change', cambiarPosicion);
  uno('espejo').addEventListener('change', cambiarPosicion);
  uno('propia').addEventListener('click', function () { ponerPosicion(propia()); mostrar(); });
  uno('camara').addEventListener('change', mostrar);
  uno('anterior').addEventListener('click', function () { dar(-1); });
  uno('siguiente').addEventListener('click', function () { dar(1); });
  uno('herramientas').addEventListener('change', encender);
  uno('de').addEventListener('change', medir);
  uno('a').addEventListener('change', medir);
  uno('acercar').addEventListener('click', function () { ampliar(0.8); });
  uno('alejar').addEventListener('click', function () { ampliar(1.25); });
  uno('encuadrar').addEventListener('click', function () { encuadrar(); pintar(); });
  window.addEventListener('resize', pintar);
  todos('form').forEach(function (hoja) { hoja.addEventListener('submit', function (evento) { evento.preventDefault(); }); });
  todos('[data-ir]').forEach(function (boton) {
    boton.addEventListener('click', function () { ir(boton.getAttribute('data-ir')); uno('visor').scrollIntoView(); });
  });

  // El navegador puede rellenar los controles con lo de otra vez sin avisar, incluso después de esta línea: se empieza siempre igual.
  function empezar() {
    todos('form').forEach(function (hoja) { hoja.reset(); });
    cambiarPieza();
    encender();
  }

  window.addEventListener('pageshow', function (evento) { if (!evento.persisted) { empezar(); } });
  empezar();
}());
