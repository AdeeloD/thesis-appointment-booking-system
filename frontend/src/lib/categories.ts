export const SERVICE_CATEGORIES = {
  'szepsegipar': 'Szépségipar',
  'spa_wellness_masszazs': 'Spa, wellness, masszázs',
  'egeszsegugyi_rendeles': 'Egészségügyi rendelés',
  'allatorvosi_kisallat': 'Állatorvosi és kisállat-szolgáltatások',
  'fitnesz_edzes': 'Fitnesz, személyi edzés, csoportos órák',
  'palya_teremfoglalas': 'Pálya, teremfoglalás',
  'fotostudio_kreativ': 'Fotóstúdió, kreatív műterem',
  'tetovalas_piercing': 'Tetoválás, piercing',
  'szerviz_javitas': 'Szerviz, javítás (autó, számítógép, telefon)',
  'oktatas': 'Oktatás',
  'egyeb': 'Egyéb'
} as const;

export type ServiceCategoryKey = keyof typeof SERVICE_CATEGORIES;

export function getCategoryName(key: string): string {
  return SERVICE_CATEGORIES[key as ServiceCategoryKey] || key;
}

export function getCategoryOptions(): Array<{ value: string; label: string }> {
  return Object.entries(SERVICE_CATEGORIES).map(([value, label]) => ({
    value,
    label
  }));
}
