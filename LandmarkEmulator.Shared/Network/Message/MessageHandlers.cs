using System.Linq.Expressions;

namespace LandmarkEmulator.Shared.Network.Message
{
    /// <summary>
    /// What the message managers (protocol, auth, gateway, zone) build by reflection at start-up: a compiled
    /// constructor per message type, and a compiled call per handler method.
    /// </summary>
    public static class MessageHandlers
    {
        /// <summary>A compiled <c>() =&gt; new T()</c> for a message type with a parameterless constructor.</summary>
        public static TDelegate Factory<TDelegate>(Type type) where TDelegate : Delegate
            => Expression.Lambda<TDelegate>(Expression.New(type.GetConstructor(Type.EmptyTypes))).Compile();

        /// <summary>The methods declared by <paramref name="types"/> that carry <typeparamref name="TAttribute"/>, with it.</summary>
        public static IEnumerable<(MethodInfo Method, TAttribute Attribute)> Methods<TAttribute>(IEnumerable<Type> types)
            where TAttribute : Attribute
        {
            foreach (Type type in types)
                foreach (MethodInfo method in type.GetMethods())
                    if (method.DeclaringType == type && method.GetCustomAttribute<TAttribute>() is TAttribute attribute)
                        yield return (method, attribute);
        }

        /// <summary>
        /// A handler method as a <typeparamref name="TDelegate"/>(session, message): either static, taking (session, message),
        /// or an instance method of the session class, taking (message). Arguments are cast to the method's own types.
        /// </summary>
        public static TDelegate Compile<TDelegate>(MethodInfo method, Type sessionType, Type messageType) where TDelegate : Delegate
        {
            ParameterExpression session = Expression.Parameter(sessionType);
            ParameterExpression message = Expression.Parameter(messageType);
            ParameterInfo[] parameters = method.GetParameters();
            Debug.Assert(parameters.Length == (method.IsStatic ? 2 : 1));
            Debug.Assert(sessionType.IsAssignableFrom(method.IsStatic ? parameters[0].ParameterType : method.DeclaringType));

            MethodCallExpression call = method.IsStatic
                ? Expression.Call(method, Expression.Convert(session, parameters[0].ParameterType),
                    Expression.Convert(message, parameters[1].ParameterType))
                : Expression.Call(Expression.Convert(session, method.DeclaringType), method,
                    Expression.Convert(message, parameters[0].ParameterType));
            return Expression.Lambda<TDelegate>(call, session, message).Compile();
        }

        /// <summary>
        /// Runs one message handler for a session. Any failure is logged; false when it was an
        /// <see cref="InvalidPacketValueException"/> (a value the packet may not carry), on which the session drops the connection.
        /// </summary>
        public static bool Run(ILogger log, Action handler)
        {
            try
            {
                handler();
            }
            catch (InvalidPacketValueException exception)
            {
                log.Error(exception);
                return false;
            }
            catch (Exception exception)
            {
                log.Error(exception);
            }
            return true;
        }
    }
}
