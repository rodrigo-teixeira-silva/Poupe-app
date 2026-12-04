import React, { useEffect, useMemo, useRef, useState } from 'react';
import { Animated, Easing, StyleSheet, Text, View } from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import { C } from '@/theme';

type Props = {
  pronto?: boolean;
  onFinish: () => void;
};

const MOEDAS = [-16, 0, 16];
const INTERVALO = 300;
const QUEDA = 520;
const PULO = 0.1;

export default function SplashScreen({ pronto = true, onFinish }: Props) {
  const moedas = useRef(MOEDAS.map(() => new Animated.Value(0))).current;
  const pulos = useRef(MOEDAS.map(() => new Animated.Value(0))).current;
  const titulo = useRef(new Animated.Value(0)).current;
  const saida = useRef(new Animated.Value(1)).current;
  const [introFim, setIntroFim] = useState(false);

  const base = useRef(new Animated.Value(1)).current;
  const escalaCarteira = useMemo(
    () => Animated.add(base, Animated.add(Animated.add(pulos[0], pulos[1]), pulos[2])),
    [base, pulos]
  );

  useEffect(() => {
    const animacoes = MOEDAS.map((_, i) =>
      Animated.sequence([
        Animated.delay(i * INTERVALO),
        Animated.timing(moedas[i], { toValue: 1, duration: QUEDA, easing: Easing.in(Easing.quad), useNativeDriver: true }),
        Animated.timing(pulos[i], { toValue: PULO, duration: 90, useNativeDriver: true }),
        Animated.spring(pulos[i], { toValue: 0, friction: 4, useNativeDriver: true }),
      ])
    );

    Animated.sequence([
      Animated.parallel(animacoes, { stopTogether: false }),
      Animated.delay(150),
      Animated.timing(titulo, { toValue: 1, duration: 450, easing: Easing.out(Easing.cubic), useNativeDriver: true }),
      Animated.delay(350),
    ]).start(({ finished }) => {
      if (finished) setIntroFim(true);
    });
  }, [moedas, pulos, titulo]);

  useEffect(() => {
    if (!introFim || !pronto) return;
    Animated.timing(saida, { toValue: 0, duration: 250, useNativeDriver: true }).start(({ finished }) => {
      if (finished) onFinish();
    });
  }, [introFim, pronto, saida, onFinish]);

  return (
    <Animated.View style={[s.tela, { opacity: saida }]}>
      <View style={s.palco}>
        {moedas.map((m, i) => (
          <Animated.View
            key={i}
            style={[
              s.moeda,
              {
                left: 50 + MOEDAS[i] - 14,
                opacity: m.interpolate({ inputRange: [0, 0.15, 0.9, 1], outputRange: [0, 1, 1, 0] }),
                transform: [
                  { translateY: m.interpolate({ inputRange: [0, 1], outputRange: [0, 178] }) },
                  { scale: m.interpolate({ inputRange: [0, 1], outputRange: [1, 0.5] }) },
                ],
              },
            ]}
          >
            <Text style={s.moedaTexto}>R$</Text>
          </Animated.View>
        ))}

        <Animated.View style={[s.carteira, { transform: [{ scale: escalaCarteira }] }]}>
          <Ionicons name="wallet-outline" size={84} color={C.onInk} />
        </Animated.View>
      </View>

      <Animated.View
        style={{
          alignItems: 'center',
          opacity: titulo,
          transform: [{ translateY: titulo.interpolate({ inputRange: [0, 1], outputRange: [12, 0] }) }],
        }}
      >
        <Text style={s.titulo}>Poup</Text>
        <Text style={s.subtitulo}>Controle financeiro pessoal</Text>
      </Animated.View>
    </Animated.View>
  );
}

const s = StyleSheet.create({
  tela: { ...StyleSheet.absoluteFillObject, backgroundColor: C.ink, alignItems: 'center', justifyContent: 'center', zIndex: 10 },
  palco: { width: 100, height: 230, marginBottom: 12 },
  moeda: {
    position: 'absolute',
    top: 0,
    width: 28,
    height: 28,
    borderRadius: 14,
    backgroundColor: C.onInk,
    alignItems: 'center',
    justifyContent: 'center',
  },
  moedaTexto: { color: C.ink, fontSize: 10, fontWeight: '800' },
  carteira: { position: 'absolute', bottom: 0, alignSelf: 'center' },
  titulo: { color: C.onInk, fontSize: 32, fontWeight: '800' },
  subtitulo: { color: C.onInkMuted, fontSize: 14, marginTop: 4 },
});