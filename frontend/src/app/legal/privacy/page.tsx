export default function PrivacyPage() {
  return (
    <div className="min-h-screen bg-gray-50 py-12">
      <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
        <div className="bg-white shadow rounded-lg p-8">
          <h1 className="text-3xl font-bold text-gray-900 mb-8">
            Adatvédelmi Szabályzat
          </h1>

          <div className="prose max-w-none">
            <h2 className="text-xl font-semibold text-gray-900 mb-4">1. Adatkezelő</h2>
            <p className="text-gray-700 mb-6">
              Adatkezelő: BookingSystem
              <br />
             info@idopontfoglaló.hu
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">2. Kezelt adatok köre</h2>
            <p className="text-gray-700 mb-6">
              A következő személyes adatokat kezeljük:
            </p>
            <ul className="list-disc list-inside text-gray-700 mb-6 space-y-2">
              <li>Név (keresztnév, vezetéknév)</li>
              <li>E-mail cím</li>
              <li>Telefonszám</li>
              <li>Vállalkozás adatai (szolgáltatók esetén)</li>
              <li>Foglalási adatok</li>
            </ul>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">3. Adatkezelés célja</h2>
            <p className="text-gray-700 mb-6">
              Az adatkezelés célja:
            </p>
            <ul className="list-disc list-inside text-gray-700 mb-6 space-y-2">
              <li>Szolgáltatás nyújtása</li>
              <li>Időpontfoglalás kezelése</li>
              <li>Kapcsolattartás</li>
            </ul>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">4. Adatkezelés jogalapja</h2>
            <p className="text-gray-700 mb-6">
              Az adatkezelés jogalapja a GDPR 6. cikk (1) bekezdésének b) pontja
              szerinti szerződés teljesítése és a hozzájárulás.
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">5. Adattárolás időtartama</h2>
            <p className="text-gray-700 mb-6">
              Az adatokat a szolgáltatás nyújtásához szükséges ideig tároljuk,
              de legfeljebb 5 évig.
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">6. Adatkezelési jogok</h2>
            <p className="text-gray-700 mb-6">
              Ön jogosult:
            </p>
            <ul className="list-disc list-inside text-gray-700 mb-6 space-y-2">
              <li>Adataihoz való hozzáférésre</li>
              <li>Adatok helyesbítésére</li>
              <li>Adatok törlésére</li>
              <li>Adatkezelés korlátozására</li>
              <li>Adatportabilitásra</li>
              <li>Tiltakozásra</li>
            </ul>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">7. Sütik (cookies)</h2>
            <p className="text-gray-700 mb-6">
              Weboldalunk sütiket használ a felhasználói élmény javítása érdekében.
              A sütik használatát a böngésző beállításaiban tilthatja le.
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">8. Kapcsolat</h2>
            <p className="text-gray-700 mb-6">
              Adatvédelmi kérdéseivel kapcsolatban keressen minket az
              info@idopontfoglaló.hu e-mail címen.
            </p>

            <p className="text-sm text-gray-500 mt-8">
              Utolsó frissítés: 2025. szeptember 17.
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}