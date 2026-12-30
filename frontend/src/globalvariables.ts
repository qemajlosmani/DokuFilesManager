export const globalvariables = {
  /**
   * Base path of the API. It is relative on purpose: in Docker nginx forwards
   * /api to the backend, and `npm start` does the same through proxy.conf.json.
   */
  apiUrl: '/api',
};
