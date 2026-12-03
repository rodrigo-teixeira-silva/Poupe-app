import React, { useEffect, useState } from 'react';
import { Text, TextInput } from 'react-native';
import Sheet, { Field, Btn, inputStyle } from './Sheet';
import { C } from '../theme';
import { parseValor, valorToInput } from '../utils';
import type { MonthData } from '../types';

type MonthPatch = Pick<MonthData, 'rendaExtra' | 'valoresAParte'> & Partial<Pick<MonthData, 'rendaBase'>>;

interface Props {
  visible: boolean;
  title: string;
  month?: MonthData;
  /** Renda base efetiva do mês (a própria do mês ou a da configuração). */
  rendaBase: number;
  onSave: (patch: MonthPatch) => void;
  onClose: () => void;
}

export default function MonthModal({ visible, title, month, rendaBase, onSave, onClose }: Props) {
  const [base, setBase] = useState('');
  const [extra, setExtra] = useState('');
  const [valoresAParte, setValoresAParte] = useState('');

  useEffect(() => {
    if (visible) {
      setBase(valorToInput(rendaBase));
      setExtra(valorToInput(month?.rendaExtra));
      setValoresAParte(valorToInput(month?.valoresAParte));
    }
  }, [visible, month, rendaBase]);

  const salvar = () => {
    const patch: MonthPatch = { rendaExtra: parseValor(extra), valoresAParte: parseValor(valoresAParte) };
    // Só grava a renda base no mês se o usuário a alterou; senão o mês continua seguindo a configuração
    const novaBase = parseValor(base);
    if (novaBase !== rendaBase) patch.rendaBase = novaBase;
    onSave(patch);
  };

  return (
    <Sheet visible={visible} title={title} onClose={onClose}>
      <Field label="Renda base do mês">
        <TextInput style={inputStyle} value={base} onChangeText={setBase} keyboardType="decimal-pad" placeholder="0,00" placeholderTextColor={C.muted} />
      </Field>
      <Field label="Renda extra (Unip e outras)">
        <TextInput style={inputStyle} value={extra} onChangeText={setExtra} keyboardType="decimal-pad" placeholder="0,00" placeholderTextColor={C.muted} />
      </Field>
      <Field label="Valores à parte (fora do cálculo)">
        <TextInput style={inputStyle} value={valoresAParte} onChangeText={setValoresAParte} keyboardType="decimal-pad" placeholder="0,00" placeholderTextColor={C.muted} />
      </Field>
      <Text style={{ color: C.muted, fontSize: 12, marginBottom: 12 }}>
        A renda base vem dos Ajustes. Altere aqui só para corrigir este mês.
      </Text>
      <Btn label="Salvar" onPress={salvar} />
    </Sheet>
  );
}
