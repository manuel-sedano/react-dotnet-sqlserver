#!/usr/bin/env python3
"""Linter de nomenclatura SQL para YPF.

Valida nombres de tablas, vistas, campos y stored procedures contra la guía
de estilo de YPF: PascalCase, sin guiones bajos/separadores, sin acentos/ñ,
sin palabras reservadas; IDs y FKs con prefijo 'Id'; SPs con patrón
[Prefijo_]Entidad_Accion (Accion in Select/Insert/Update/Delete).

Uso:
    python check_sql_naming.py --kind table   Proveedor IdProveedor
    python check_sql_naming.py --kind field   Nombre id_proveedor
    python check_sql_naming.py --kind sp       se_Funcion_Insert sp_GetUsers
    python check_sql_naming.py --kind view     PersonaCompetencia

Exit 0 = todos válidos, 1 = al menos uno inválido.
"""
import argparse
import re
import sys
import unicodedata

RESERVED = {
    "select", "insert", "update", "delete", "from", "where", "join", "table",
    "view", "index", "order", "group", "by", "having", "user", "key", "primary",
    "foreign", "default", "and", "or", "not", "null", "values", "into", "set",
    "create", "drop", "alter", "column", "database", "procedure", "function",
}
SP_ACTIONS = {"Select", "Insert", "Update", "Delete"}
PASCAL_RE = re.compile(r"^[A-Z][A-Za-z0-9]*$")  # PascalCase, sin _ ni separadores


def has_accents_or_enye(s: str) -> bool:
    if "ñ" in s or "Ñ" in s:
        return True
    return any(unicodedata.category(c) == "Mn" for c in unicodedata.normalize("NFD", s))


def base_checks(name: str):
    errs = []
    if has_accents_or_enye(name):
        errs.append("no debe contener acentos ni ñ")
    if "_" in name:
        errs.append("no debe usar guiones bajos ni separadores (usar PascalCase)")
    if name.lower() in RESERVED:
        errs.append(f"'{name}' es una palabra reservada del motor")
    return errs


def check_pascal(name: str):
    errs = base_checks([c for c in name if True] and name)
    if not PASCAL_RE.match(name.replace("_", "")):
        errs.append("debe ser PascalCase (inicia en mayúscula, sin separadores)")
    return errs


def check_table_or_view(name: str):
    return base_checks(name) + ([] if PASCAL_RE.match(name) else ["debe ser PascalCase"])


def check_field(name: str):
    errs = base_checks(name) + ([] if PASCAL_RE.match(name) else ["debe ser PascalCase"])
    # Heurística: si parece un id/fk, debe prefijar 'Id'
    low = name.lower()
    if (low.endswith("id") or low.startswith("id")) and not name.startswith("Id"):
        errs.append("los campos ID/FK deben prefijarse con 'Id' (ej. IdProveedor)")
    return errs


def check_sp(name: str):
    errs = []
    if has_accents_or_enye(name):
        errs.append("no debe contener acentos ni ñ")
    # admite prefijo opcional: [prefijo_]Entidad_Accion
    parts = name.split("_")
    if len(parts) < 2:
        errs.append("un SP debe seguir [Prefijo_]Entidad_Accion (ej. se_Funcion_Insert)")
        return errs
    action = parts[-1]
    if action not in SP_ACTIONS:
        # SPs no-CRUD son válidos pero advertimos si parece CRUD mal nombrado
        if action.lower() in {a.lower() for a in SP_ACTIONS}:
            errs.append(f"la acción '{action}' debe ir capitalizada: {action.capitalize()}")
        elif name.lower().startswith("sp_") or "get" in name.lower():
            errs.append("evitar prefijo genérico 'sp_'/'get'; usar Entidad_Accion (Select/Insert/Update/Delete)")
    # entidad en PascalCase
    entity = parts[-2]
    if entity and not PASCAL_RE.match(entity):
        errs.append(f"la entidad '{entity}' debe ser PascalCase")
    return errs


CHECKERS = {
    "table": check_table_or_view,
    "view": check_table_or_view,
    "field": check_field,
    "sp": check_sp,
}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--kind", required=True, choices=CHECKERS.keys())
    ap.add_argument("names", nargs="+")
    args = ap.parse_args()

    checker = CHECKERS[args.kind]
    ok = True
    for n in args.names:
        errs = checker(n)
        if errs:
            ok = False
            print(f"❌ {n}")
            for e in errs:
                print(f"   - {e}")
        else:
            print(f"✅ {n}")
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
