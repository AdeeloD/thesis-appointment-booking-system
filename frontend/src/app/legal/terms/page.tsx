export default function TermsPage() {
  return (
    <div className="min-h-screen bg-gray-50 py-12">
      <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
        <div className="bg-white shadow rounded-lg p-8">
          <h1 className="text-3xl font-bold text-gray-900 mb-8">
            Általános Szerződési Feltételek
          </h1>

          <div className="prose max-w-none">
            <h2 className="text-xl font-semibold text-gray-900 mb-4">1. Bevezetés</h2>
            <p className="text-gray-700 mb-6">
              Jelen Általános Szerződési Feltételek (ÁSZF) szabályozzák a BookingSystem
              online foglalási rendszer használatát. A szolgáltatás igénybevételével
              elfogadja ezen feltételeket.
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">2. Szolgáltatás leírása</h2>
            <p className="text-gray-700 mb-6">
              A BookingSystem egy online foglalási platform, amely lehetővé teszi
              szolgáltatók és ügyfelek számára az időpontfoglalást és -kezelést.
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">3. Felhasználói felelősség</h2>
            <p className="text-gray-700 mb-6">
              A felhasználó köteles valós adatok megadására és a rendszer rendeltetésszerű
              használatára. Tilos a rendszer visszaélésszerű használata.
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">4. Szellemi tulajdon</h2>
            <p className="text-gray-700 mb-6">
              A platform tartalma szerzői jog védelme alatt áll. A tartalom engedély
              nélküli másolása vagy terjesztése tilos.
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">5. Lemondási jog</h2>
            <p className="text-gray-700 mb-6">
              A foglalások lemondása a szolgáltató által meghatározott feltételek
              szerint lehetséges.
            </p>

            <h2 className="text-xl font-semibold text-gray-900 mb-4">6. Kapcsolat</h2>
            <p className="text-gray-700 mb-6">
              Kérdés esetén keressen minket az idopontfoglalo@gmail.com e-mail címen.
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