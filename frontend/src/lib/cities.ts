import varmeData from '@/data/varmegyek.json';

export interface CityData {
  iranyitoszam: number;
  rang: string;
  szelesseg: number;
  hosszusag: number;
}

export interface CountyData {
  [cityName: string]: CityData;
}

export interface VarmeData {
  [countyName: string]: CountyData;
}

// Get all city names from all counties
export function getAllCities(): string[] {
  const cities: string[] = [];
  const data = varmeData as VarmeData;

  Object.values(data).forEach((county: CountyData) => {
    Object.keys(county).forEach((cityName: string) => {
      cities.push(cityName);
    });
  });

  return cities.sort();
}

// Get all counties
export function getCounties(): string[] {
  const data = varmeData as VarmeData;
  return Object.keys(data).sort();
}

// Get cities by county
export function getCitiesByCounty(countyName: string): string[] {
  const data = varmeData as VarmeData;
  const county = data[countyName];
  if (!county) return [];
  return Object.keys(county).sort();
}

// Get city data
export function getCityData(cityName: string): CityData | null {
  const data = varmeData as VarmeData;
  for (const county of Object.values(data)) {
    if (county[cityName]) {
      return county[cityName];
    }
  }
  return null;
}
