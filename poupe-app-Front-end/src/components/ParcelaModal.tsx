import React, { useEffect, useState } from 'react';
import { TextInput } from 'react-native';
import Sheet, { Field, Btn, inputStyle } from './Sheet';
import { C } from '../theme';
import { parseValor, valorToInput } from '../utils';
import type { Parcela } from '../types';

interface Form {
  nome: string;
  valor: string;
  total: string;
  inicio: string; // guardado como MM/AAAA (formato da tela)
}

const EMPTY: Form = { nome: '', valor: '', total: '', inicio: '' };

// Digitou só números → formata como MM/AAAA
const maskMesAno = (text: string) => {
  const d = text.replace(/\D/g, '').slice(0, 6);
  return d.length <= 2 ? d : `${d.slice(0, 2)}/${d.slice(2)}`;
};

// AAAA-MM (back) → MM/AAAA (tela)
const isoToMask = (iso: string) => {
  const m = /^(\d{4})-(\d{2})$/.exec(iso);
  return m ? `${m[2]}/${m[1]}` : '';
};

// MM/AAAA (tela) → AAAA-MM (back)
const maskToIso = (mask: string) => {
  const m = /^(\d{2})\/(\d{4})$/.exec(mask);
  return m ? `${m[2]}-${m[1]}` : '';
};

interface Props {
  visible: boolean;
  parcela: Parcela | null;
  onSave: (p: Parcela) => void;
  onDelete: (id: string) => void;
  /** Cria um lançamento por parcela nos meses em que elas caem (só parcelamentos já salvos). */
  onGerarLancamentos: (id: string) => void;
  onClose: () => void;
}

export default function ParcelaModal({ visible, parcela, onSave, onDelete, onGerarLancamentos, onClose }: Props) {
  const [f, setF] = useState<Form>(EMPTY);

  useEffect(() => {
    if (!visible) return;
    setF(
      parcela
        ? {
            nome: parcela.nome,
            valor: valorToInput(parcela.valor),
            total: String(parcela.total),
            inicio: isoToMask(parcela.inicio),
          }
        : EMPTY
    );
  }, [visible, parcela]);

  const set = (k: keyof Form) => (v: string) => setF((p) => ({ ...p, [k]: v }));
  const okInicio = /^(0[1-9]|1[0-2])\/\d{4}$/.test(f.inicio);
  const can = f.nome.trim() && parseInt(f.total, 10) > 0 && okInicio;

  return (
    <Sheet visible={visible} title={parcela ? 'Editar parcelamento' : 'Novo parcelamento'} onClose={onClose}>
      <Field label="Item">
        <TextInput
          style={inputStyle}
          value={f.nome}
          onChangeText={set('nome')}
          placeholder="Ex.: TV"
          placeholderTextColor={C.muted}
        />
      </Field>
      <Field label="Valor da parcela (R$)">
        <TextInput
          style={inputStyle}
          value={f.valor}
          onChangeText={set('valor')}
          keyboardType="decimal-pad"
          placeholder="0,00"
          placeholderTextColor={C.muted}
        />
      </Field>
      <Field label="Número de parcelas">
        <TextInput
          style={inputStyle}
          value={f.total}
          onChangeText={set('total')}
          keyboardType="number-pad"
          placeholder="10"
          placeholderTextColor={C.muted}
        />
      </Field>
      <Field label="1ª parcela (MM/AAAA)">
        <TextInput
          style={inputStyle}
          value={f.inicio}
          onChangeText={(v) => set('inicio')(maskMesAno(v))}
          keyboardType="number-pad"
          placeholder="01/2026"
          placeholderTextColor={C.muted}
          maxLength={7}
        />
      </Field>
      <Btn
        label="Salvar"
        style={!can && { opacity: 0.4 }}
        onPress={() =>
          can &&
          onSave({
            id: parcela?.id ?? '',
            nome: f.nome.trim(),
            valor: parseValor(f.valor),
            total: parseInt(f.total, 10),
            inicio: maskToIso(f.inicio), // envia AAAA-MM para o back
          })
        }
      />
      {parcela && <Btn kind="ghost" label="Gerar lançamentos nos meses" onPress={() => onGerarLancamentos(parcela.id)} />}
      {parcela && <Btn kind="danger" label="Excluir parcelamento" onPress={() => onDelete(parcela.id)} />}
    </Sheet>
  );
}