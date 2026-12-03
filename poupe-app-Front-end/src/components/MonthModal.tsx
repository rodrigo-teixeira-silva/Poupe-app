import React, { useEffect, useState } from 'react';
import { Text, TextInput } from 'react-native';
import Sheet, { Field, Btn, inputStyle } from './Sheet';
import { C } from '../theme';
import { parseValor, valorToInput } from '../utils';
import type { MonthData } from '../types';

interface Props {
  visible: boolean;
  title: string;
  month?: MonthData;
  onSave: (patch: Pick<MonthData, 'rendaExtra' | 'valoresAParte'>) => void;
  onClose: () => void;
}

export default function MonthModal({ visible, title, month, onSave, onClose }: Props) {
  const [extra, setExtra] = useState('');
  const [valoresAParte, setValoresAParte] = useState('');

  useEffect(() => {
    if (visible) {
      setExtra(valorToInput(month?.rendaExtra));
      setValoresAParte(valorToInput(month?.valoresAParte));
    }
  }, [visible, month]);

  return (
    <Sheet visible={visible} title={title} onClose={onClose}>
      <Field label="Renda extra (Unip e outras)">
        <TextInput style={inputStyle} value={extra} onChangeText={setExtra} keyboardType="decimal-pad" placeholder="0,00" placeholderTextColor={C.muted} />
      </Field>
      <Field label="Valores à parte (fora do cálculo)">
        <TextInput style={inputStyle} value={valoresAParte} onChangeText={setValoresAParte} keyboardType="decimal-pad" placeholder="0,00" placeholderTextColor={C.muted} />
      </Field>
      <Btn label="Salvar" onPress={() => onSave({ rendaExtra: parseValor(extra), valoresAParte: parseValor(valoresAParte) })} />
    </Sheet>
  );
}
